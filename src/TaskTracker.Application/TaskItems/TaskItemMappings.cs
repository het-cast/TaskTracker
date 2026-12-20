using System.Linq.Expressions;
using TaskTracker.Application.Tags;
using TaskTracker.Domain.Entities;

namespace TaskTracker.Application.TaskItems;

internal static class TaskItemMappings
{
    // An Expression (not a compiled Func) so EF can translate the nested Tags
    // projection into SQL: a LEFT JOIN through task_item_tags, in the SAME query (no N+1).
    public static readonly Expression<Func<TaskItem, TaskItemResponse>> ToResponse =
        t => new TaskItemResponse(
            t.Id,
            t.ProjectId,
            t.Title,
            t.Description,
            t.Status,
            t.DueDate,
            t.Tags.OrderBy(tag => tag.Name).Select(tag => new TagResponse(tag.Id, tag.Name)).ToList(),
            t.CreatedAt,
            t.UpdatedAt
        );
}
