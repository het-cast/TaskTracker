namespace TaskTracker.Application.Projects;

public interface IProjectService
{
    Task<IReadOnlyList<ProjectResponse>> GetAllAsync(CancellationToken cancellationToken);
    Task<ProjectResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<ProjectResponse> CreateAsync(
        CreateProjectRequest request,
        CancellationToken cancellationToken
    );
    Task UpdateAsync(Guid id, UpdateProjectRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
