using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TaskTracker.Application.Common.Security;

namespace TaskTracker.Infrastructure.Identity;

public static class DevelopmentSeeder
{
    // Development only (called from Program.cs behind IsDevelopment()). Creates an Admin from
    // user-secrets (Seed:AdminEmail / Seed:AdminPassword), so nobody needs to hand-edit
    // asp_net_user_roles. In production, admins are created by a deliberate, audited process.
    // Idempotent: safe to run on every startup.
    public static async Task SeedDevelopmentAdminAsync(this IServiceProvider services)
    {
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        IConfiguration configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        ILogger logger = scope
            .ServiceProvider.GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(DevelopmentSeeder));

        string? email = configuration["Seed:AdminEmail"];
        string? password = configuration["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "Seed:AdminEmail / Seed:AdminPassword not configured; no admin user seeded"
            );
            return;
        }

        UserManager<ApplicationUser> userManager = scope.ServiceProvider.GetRequiredService<
            UserManager<ApplicationUser>
        >();

        ApplicationUser? admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
            };
            EnsureSucceeded(await userManager.CreateAsync(admin, password));
            logger.LogInformation("Seeded development admin user {UserId}", admin.Id);
        }

        if (!await userManager.IsInRoleAsync(admin, Roles.Admin))
        {
            EnsureSucceeded(await userManager.AddToRoleAsync(admin, Roles.Admin));
        }
    }

    // Fail loudly: a half-seeded dev environment is worse than a crash with a clear message.
    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "Seeding the development admin failed: "
                    + string.Join("; ", result.Errors.Select(e => e.Description))
            );
        }
    }
}
