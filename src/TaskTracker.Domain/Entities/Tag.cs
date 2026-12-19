using TaskTracker.Domain.Common;

namespace TaskTracker.Domain.Entities;

public class Tag : BaseEntity
{
    public required string Name { get; set; }

    public ICollection<TaskItem> TaskItems { get; set; } = [];
}
