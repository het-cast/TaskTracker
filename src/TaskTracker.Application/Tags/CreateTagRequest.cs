using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Application.Tags;

public sealed record CreateTagRequest
{
    [Required]
    [MaxLength(50)] // matches HasMaxLength(50) in TagConfiguration
    public string Name { get; init; } = string.Empty;
}
