using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Application.TaskItems;

public sealed record CreateTaskItemRequest
{
    [Required]
    [MaxLength(200)]
    public string Title { get; init; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; init; }

    // DateTimeOffset keeps the client's offset (+05:30), so the instant is unambiguous.
    // Converted to UTC before storing.
    public DateTimeOffset? DueDate { get; init; }
}
