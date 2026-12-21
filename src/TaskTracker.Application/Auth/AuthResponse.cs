namespace TaskTracker.Application.Auth;

// Expiry times let the client refresh proactively instead of waiting for a 401.
public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc
);
