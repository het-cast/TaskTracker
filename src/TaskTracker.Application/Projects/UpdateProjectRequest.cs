using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Application.Projects;

public sealed record UpdateProjectRequest
{
    [Required]
    [MaxLength(100)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(500)] // must match HasMaxLength(500) in ProjectConfiguration, or the DB rejects it with a 500
    public string? Description { get; init; }
}
