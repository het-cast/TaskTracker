using System.Linq.Expressions;
using TaskTracker.Domain.Entities;

namespace TaskTracker.Application.Projects;

internal static class ProjectMappings
{
    public static readonly Expression<Func<Project, ProjectResponse>> ToResponse =
        p => new ProjectResponse(
            p.Id,
            p.Name,
            p.Description,
            p.Tasks.Count,
            p.CreatedAt,
            p.UpdatedAt
        );
}
