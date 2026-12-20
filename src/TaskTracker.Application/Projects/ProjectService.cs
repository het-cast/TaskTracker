using Microsoft.EntityFrameworkCore;
using TaskTracker.Application.Common.Exceptions;
using TaskTracker.Application.Common.Interfaces;
using TaskTracker.Domain.Entities;

namespace TaskTracker.Application.Projects;

internal sealed class ProjectService : IProjectService
{
    // readonly: assigned once in the constructor, can never be swapped out.
    private readonly IApplicationDbContext _dbContext;

    public ProjectService(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ProjectResponse>> GetAllAsync(
        CancellationToken cancellationToken
    )
    {
        // No AsNoTracking() needed: projecting into a DTO with Select means
        // EF never tracks anything. AsNoTracking matters when you return ENTITIES.
        List<ProjectResponse> projects = await _dbContext
            .Projects.OrderBy(p => p.Name)
            .Select(ProjectMappings.ToResponse)
            .ToListAsync(cancellationToken);

        return projects;
    }

    public async Task<ProjectResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        ProjectResponse? project = await _dbContext
            .Projects.Where(p => p.Id == id)
            .Select(ProjectMappings.ToResponse)
            .FirstOrDefaultAsync(cancellationToken);

        return project ?? throw new NotFoundException(nameof(Project), id);
    }

    public async Task<ProjectResponse> CreateAsync(
        CreateProjectRequest request,
        CancellationToken cancellationToken
    )
    {
        Project project = new()
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
        };

        // Add, not AddAsync: AddAsync exists only for rare async value generators.
        _dbContext.Projects.Add(project);
        await _dbContext.SaveChangesAsync(cancellationToken); // sets CreatedAtUtc via our override

        return new ProjectResponse(
            project.Id,
            project.Name,
            project.Description,
            0,
            project.CreatedAt,
            project.UpdatedAt
        );
    }

    public async Task UpdateAsync(
        Guid id,
        UpdateProjectRequest request,
        CancellationToken cancellationToken
    )
    {
        // Load TRACKED entity, change properties; EF detects changes and generates
        // an UPDATE for only the modified columns on SaveChanges.
        Project project = await _dbContext.Projects.FirstOrDefaultAsync(
            p => p.Id == id,
            cancellationToken
        ) ?? throw new NotFoundException(nameof(Project), id);

        project.Name = request.Name.Trim();
        project.Description = request.Description?.Trim();

        await _dbContext.SaveChangesAsync(cancellationToken); // sets UpdatedAtUtc
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        // ExecuteDeleteAsync: ONE SQL DELETE, no SELECT first, no change tracking.
        // The DB's ON DELETE CASCADE removes the project's tasks.
        int deletedCount = await _dbContext
            .Projects.Where(p => p.Id == id)
            .ExecuteDeleteAsync(cancellationToken);

        if (deletedCount == 0)
        {
            throw new NotFoundException(nameof(Project), id);
        }
    }
}
