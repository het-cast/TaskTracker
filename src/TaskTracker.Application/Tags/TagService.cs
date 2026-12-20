using Microsoft.EntityFrameworkCore;
using TaskTracker.Application.Common.Exceptions;
using TaskTracker.Application.Common.Interfaces;
using TaskTracker.Domain.Entities;

namespace TaskTracker.Application.Tags;

internal sealed class TagService : ITagService
{
    private readonly IApplicationDbContext _dbContext;

    public TagService(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<TagResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        // Tags are a small lookup list, so no paging here (unlike tasks).
        List<TagResponse> tags = await _dbContext
            .Tags.OrderBy(t => t.Name)
            .Select(TagMappings.ToResponse)
            .ToListAsync(cancellationToken);

        return tags;
    }

    public async Task<TagResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        TagResponse? tag = await _dbContext
            .Tags.Where(t => t.Id == id)
            .Select(TagMappings.ToResponse)
            .FirstOrDefaultAsync(cancellationToken);

        return tag ?? throw new NotFoundException(nameof(Tag), id);
    }

    public async Task<TagResponse> CreateAsync(
        CreateTagRequest request,
        CancellationToken cancellationToken
    )
    {
        string name = request.Name.Trim();

        // App-level check = friendly 409. The unique index is the real guarantee:
        // two concurrent requests can both pass this check (race condition).
        bool exists = await _dbContext.Tags.AnyAsync(t => t.Name == name, cancellationToken);
        if (exists)
        {
            throw new ConflictException($"A tag named '{name}' already exists.");
        }

        Tag tag = new() { Name = name };
        _dbContext.Tags.Add(tag);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new TagResponse(tag.Id, tag.Name);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        // ON DELETE CASCADE on task_item_tags.tag_id removes the links; tasks stay.
        int deletedCount = await _dbContext
            .Tags.Where(t => t.Id == id)
            .ExecuteDeleteAsync(cancellationToken);

        if (deletedCount == 0)
        {
            throw new NotFoundException(nameof(Tag), id);
        }
    }
}
