using Microsoft.EntityFrameworkCore;
using TaskTracker.Application.Common.Exceptions;
using TaskTracker.Application.Common.Extensions;
using TaskTracker.Application.Common.Interfaces;
using TaskTracker.Application.Common.Models;
using TaskTracker.Domain.Entities;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Application.TaskItems;

internal sealed class TaskItemService : ITaskItemService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;

    public TaskItemService(IApplicationDbContext dbContext, ICurrentUserService currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    // A task belongs to whoever owns its project. t.Project.OwnerId in a query is translated
    // to an INNER JOIN on projects (it is NOT lazy loading: nothing is loaded into memory).
    // Every method below starts from this, so other users' tasks are always "not found".
    private IQueryable<TaskItem> OwnedTasks
    {
        get
        {
            Guid userId = _currentUser.UserId;
            return _dbContext.TaskItems.Where(t => t.Project.OwnerId == userId);
        }
    }

    public async Task<PagedResponse<TaskItemResponse>> GetByProjectAsync(
        Guid projectId,
        GetTaskItemsQuery query,
        CancellationToken cancellationToken
    )
    {
        // Without this, an unknown project returns an empty page (200), which hides client bugs.
        await EnsureProjectExistsAsync(projectId, cancellationToken);

        // Build the query step by step; nothing hits the DB until ToPagedResponseAsync.
        IQueryable<TaskItem> tasks = OwnedTasks.Where(t => t.ProjectId == projectId);

        // Pattern match unwraps the nullable into a plain local → clean SQL parameter.
        if (query.Status is TaskItemStatus status)
        {
            tasks = tasks.Where(t => t.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            // Provider-agnostic case-insensitive search: lower(title) LIKE '%term%'.
            // Can't use a normal B-tree index (leading %). On Postgres you'd use ILIKE
            // (EF.Functions.ILike) + a pg_trgm GIN index for speed, at the cost of portability.
            string search = query.Search.Trim().ToLowerInvariant();
            tasks = tasks.Where(t => t.Title.ToLower().Contains(search));
        }

        return await tasks
            .OrderBy(t => t.DueDate) // Postgres puts NULLs LAST in ASC (SQL Server puts them first)
            .ThenBy(t => t.Id) // unique tie-breaker → deterministic pages
            .Select(TaskItemMappings.ToResponse)
            .ToPagedResponseAsync(query.Page, query.PageSize, cancellationToken);
    }

    public async Task<TaskItemResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        TaskItemResponse? task = await OwnedTasks
            .Where(t => t.Id == id)
            .Select(TaskItemMappings.ToResponse)
            .FirstOrDefaultAsync(cancellationToken);

        return task ?? throw new NotFoundException(nameof(TaskItem), id);
    }

    public async Task<TaskItemResponse> CreateAsync(
        Guid projectId,
        CreateTaskItemRequest request,
        CancellationToken cancellationToken
    )
    {
        // Check first → clean 404. Otherwise the FK violation surfaces as a 500.
        await EnsureProjectExistsAsync(projectId, cancellationToken);

        TaskItem task = new()
        {
            ProjectId = projectId,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            // .UtcDateTime → DateTime with Kind=Utc, which Npgsql requires for timestamptz.
            DueDate = request.DueDate?.UtcDateTime,
        };

        _dbContext.TaskItems.Add(task);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Re-read through the same projection so the response shape has exactly one source of truth.
        return await GetByIdAsync(task.Id, cancellationToken);
    }

    public async Task UpdateAsync(
        Guid id,
        UpdateTaskItemRequest request,
        CancellationToken cancellationToken
    )
    {
        TaskItem task =
            await OwnedTasks.FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(TaskItem), id);

        // PUT = full replacement: an omitted DueDate/Description becomes null.
        task.Title = request.Title.Trim();
        task.Description = request.Description?.Trim();
        task.DueDate = request.DueDate?.UtcDateTime;
        task.Status = request.Status;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AssignTagsAsync(
        Guid id,
        AssignTagsRequest request,
        CancellationToken cancellationToken
    )
    {
        // Include IS right here: we modify the Tags collection, so EF must know
        // the current links to work out which join rows to insert/delete.
        TaskItem task =
            await OwnedTasks
                .Include(t => t.Tags)
                .FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(TaskItem), id);

        List<Guid> requestedIds = request.TagIds.Distinct().ToList();

        // ONE query for all tags: WHERE id = ANY(@ids). Not one query per id (N+1).
        List<Tag> tags = await _dbContext
            .Tags.Where(t => requestedIds.Contains(t.Id))
            .ToListAsync(cancellationToken);

        if (tags.Count != requestedIds.Count)
        {
            HashSet<Guid> foundIds = tags.Select(t => t.Id).ToHashSet();
            Guid missingId = requestedIds.First(tagId => !foundIds.Contains(tagId));
            throw new NotFoundException(nameof(Tag), missingId);
        }

        // Diff instead of Clear() + re-add: unchanged links produce no SQL at all,
        // only real removals (DELETE) and additions (INSERT) hit the join table.
        HashSet<Guid> requestedIdSet = requestedIds.ToHashSet();
        List<Tag> tagsToRemove = task.Tags.Where(t => !requestedIdSet.Contains(t.Id)).ToList();
        foreach (Tag tag in tagsToRemove)
        {
            task.Tags.Remove(tag);
        }

        HashSet<Guid> currentIds = task.Tags.Select(t => t.Id).ToHashSet();
        foreach (Tag tag in tags.Where(t => !currentIds.Contains(t.Id)))
        {
            task.Tags.Add(tag);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        // Join rows in task_item_tags go with it via ON DELETE CASCADE.
        int deletedCount = await OwnedTasks
            .Where(t => t.Id == id)
            .ExecuteDeleteAsync(cancellationToken);

        if (deletedCount == 0)
        {
            throw new NotFoundException(nameof(TaskItem), id);
        }
    }

    private async Task EnsureProjectExistsAsync(Guid projectId, CancellationToken cancellationToken)
    {
        // AnyAsync → SELECT EXISTS(...): stops at the first match, loads nothing.
        // Includes the owner check: someone else's project is "not found" (404, not 403),
        // so you can't even probe which project ids exist.
        Guid userId = _currentUser.UserId;
        bool exists = await _dbContext.Projects.AnyAsync(
            p => p.Id == projectId && p.OwnerId == userId,
            cancellationToken
        );
        if (!exists)
        {
            throw new NotFoundException(nameof(Project), projectId);
        }
    }
}
