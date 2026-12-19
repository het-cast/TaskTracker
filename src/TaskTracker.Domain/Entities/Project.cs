namespace TaskTracker.Domain.Entities;

public class Project : AuditableEntity
{
    public required string Name { get; set; }

    public string? Description { get; set; }

    public ICollection<TaskItem> Tasks { get; } = new List<TaskItem>();
}
