using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using TaskTracker.Application.Common.Interfaces;
using TaskTracker.Domain.Entities;
using TaskTracker.Infrastructure.Identity;

namespace TaskTracker.Infrastructure.Persistence;

// IdentityDbContext adds the Identity tables (users, roles, user_roles, claims, logins,
// tokens) to OUR context: one database, one connection, one migration history, and
// registration + role assignment can share a transaction.
// <ApplicationUser, IdentityRole<Guid>, Guid> = our user type, role type, Guid keys.
public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options),
        IApplicationDbContext
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<TaskItem> TaskItems => Set<TaskItem>();
    public DbSet<Tag> Tags => Set<Tag>();

    // Not on IApplicationDbContext: only Infrastructure's AuthService touches refresh tokens.
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // MUST come first: it configures Identity's keys, indexes and relationships.
        // Skip it and you get "entity type 'IdentityUserLogin<Guid>' requires a primary key".
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    // In bigger projects this audit logic moves into a SaveChangesInterceptor (a separate class, reusable and testable). Overriding is fine at this size; just know the interceptor exists.
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        DateTime utcNow = DateTime.UtcNow;

        foreach (EntityEntry<AuditableEntity> entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = utcNow;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = utcNow;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
