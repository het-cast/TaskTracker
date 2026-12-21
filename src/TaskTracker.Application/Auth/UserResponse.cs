namespace TaskTracker.Application.Auth;

public sealed record UserResponse(Guid Id, string Email, IReadOnlyList<string> Roles);
