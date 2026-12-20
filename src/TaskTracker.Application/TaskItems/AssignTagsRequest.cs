using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Application.TaskItems;

// Full replacement: the task ends up with exactly these tags. [] removes all tags.
public sealed record AssignTagsRequest
{
    [Required] // rejects an explicit "tagIds": null
    public IReadOnlyList<Guid> TagIds { get; init; } = [];
}
