namespace TaskTracker.Application.Common.Interfaces;

// Application needs "who is calling?" but must not know about HTTP or JWT.
// Infrastructure implements this by reading the validated token's claims.
public interface ICurrentUserService
{
    // Throws UnauthorizedException (→ 401) when there is no authenticated user.
    Guid UserId { get; }
}
