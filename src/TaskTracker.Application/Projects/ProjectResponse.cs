namespace TaskTracker.Application.Projects;

public sealed record ProjectResponse(
    Guid Id,
    string Name,
    string? Description,
    int TaskCount,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc
);
