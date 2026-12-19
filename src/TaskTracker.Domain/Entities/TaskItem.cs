using TaskTracker.Domain.Enums;

namespace TaskTracker.Domain.Entities;

public class TaskItem : AuditableEntity
{
    public required string Title { get; set; }

    public string? Description { get; set; }

    public TaskItemStatus Status { get; set; } = TaskItemStatus.Todo;

    public DateTime? DueDate { get; set; }

    public Guid ProjectId { get; set; }

    public Project Project { get; set; } = null!;

    public ICollection<Tag> Tags { get; set; } = [];
}
