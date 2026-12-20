using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Application.Projects;

public sealed record UpdateProjectRequest
{
    [Required]
    [MaxLength(100)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; init; }
}
