using System.ComponentModel.DataAnnotations;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Application.TaskItems;

// Separate from CreateTaskItemRequest: they already differ (Status) and will diverge further.
public sealed record UpdateTaskItemRequest
{
    [Required]
    [MaxLength(200)]
    public string Title { get; init; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; init; }

    public DateTimeOffset? DueDate { get; init; }

    // JSON "Blocked" already fails deserialisation (400), but a NUMBER like 99 is cast
    // to the enum without complaint. EnumDataType rejects undefined values.
    [EnumDataType(typeof(TaskItemStatus))]
    public TaskItemStatus Status { get; init; }
}
