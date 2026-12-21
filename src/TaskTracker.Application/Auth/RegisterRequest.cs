using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Application.Auth;

public sealed record RegisterRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)] // Identity's email column is varchar(256)
    public string Email { get; init; } = string.Empty;

    // Only an upper bound here: the real password policy lives in ONE place (Identity options).
    // The cap stops multi-megabyte "passwords" from being hashed (a cheap DoS on a slow hash).
    [Required]
    [MaxLength(128)]
    public string Password { get; init; } = string.Empty;
}
