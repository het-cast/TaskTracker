using System.ComponentModel.DataAnnotations;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Application.TaskItems;

// Bound from the query string: ?status=InProgress&search=login&page=2&pageSize=10
public sealed record GetTaskItemsQuery
{
    [EnumDataType(typeof(TaskItemStatus))]
    public TaskItemStatus? Status { get; init; }

    [MaxLength(100)]
    public string? Search { get; init; }

    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    // Hard cap: without it, ?pageSize=1000000 dumps the whole table.
    [Range(1, 100)]
    public int PageSize { get; init; } = 20;
}
