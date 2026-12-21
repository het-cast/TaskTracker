using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Application.Auth;

// Used by both /refresh and /logout: both only need the refresh token.
public sealed record RefreshTokenRequest
{
    [Required]
    [MaxLength(200)]
    public string RefreshToken { get; init; } = string.Empty;
}
