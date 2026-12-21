namespace TaskTracker.Domain.Entities;

public class Project : AuditableEntity
{
    public required string Name { get; set; }

    public string? Description { get; set; }

    // Just the id, no navigation: the user type (ApplicationUser) belongs to Identity in
    // Infrastructure, and Domain must not reference it. The FK is still enforced in the DB.
    // Required: was nullable only during the expand/backfill migration step.
    public Guid OwnerId { get; set; }

    public ICollection<TaskItem> Tasks { get; } = new List<TaskItem>();
}
