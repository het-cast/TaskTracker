using TaskTracker.Application.Common.Models;

namespace TaskTracker.Application.TaskItems;

public interface ITaskItemService
{
    Task<PagedResponse<TaskItemResponse>> GetByProjectAsync(
        Guid projectId,
        GetTaskItemsQuery query,
        CancellationToken cancellationToken
    );
    Task<TaskItemResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<TaskItemResponse> CreateAsync(
        Guid projectId,
        CreateTaskItemRequest request,
        CancellationToken cancellationToken
    );
    Task UpdateAsync(Guid id, UpdateTaskItemRequest request, CancellationToken cancellationToken);
    Task AssignTagsAsync(Guid id, AssignTagsRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
