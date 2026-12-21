namespace TaskTracker.Infrastructure.Identity;

// Infrastructure-only entity: it's an auth mechanism detail, not part of the business domain.
public sealed class RefreshToken
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid UserId { get; init; }

    // SHA-256 of the token, never the token itself: a DB leak must not hand out live sessions
    // (same reason passwords are hashed).
    public required string TokenHash { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public DateTime ExpiresAtUtc { get; init; }

    // Set on rotation and logout. A revoked token that is presented again = probable theft.
    public DateTime? RevokedAtUtc { get; set; }
}
