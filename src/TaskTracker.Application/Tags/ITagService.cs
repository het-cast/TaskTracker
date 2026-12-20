namespace TaskTracker.Application.Tags;

public interface ITagService
{
    Task<IReadOnlyList<TagResponse>> GetAllAsync(CancellationToken cancellationToken);
    Task<TagResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<TagResponse> CreateAsync(CreateTagRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
