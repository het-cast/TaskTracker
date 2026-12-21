namespace TaskTracker.Api.Authorization;

// Named policies instead of [Authorize(Roles = "Admin")] on endpoints: the RULE lives in one
// place (Program.cs). If "admin only" later becomes "admin OR moderator", one line changes.
internal static class Policies
{
    public const string AdminOnly = nameof(AdminOnly);
}
