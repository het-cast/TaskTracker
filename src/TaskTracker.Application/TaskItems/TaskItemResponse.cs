using TaskTracker.Application.Tags;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Application.TaskItems;

public sealed record TaskItemResponse(
    Guid Id,
    Guid ProjectId,
    string Title,
    string? Description,
    TaskItemStatus Status,
    DateTime? DueDateUtc,
    IReadOnlyList<TagResponse> Tags,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc
);
