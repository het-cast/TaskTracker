namespace TaskTracker.Application.Common.Security;

// Constants, not magic strings: used when assigning roles (Infrastructure),
// seeding them (migration) and checking them (Api policies).
public static class Roles
{
    public const string Admin = "Admin";
    public const string User = "User";
}
