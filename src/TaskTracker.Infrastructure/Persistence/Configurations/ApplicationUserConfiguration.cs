using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskTracker.Infrastructure.Identity;

namespace TaskTracker.Infrastructure.Persistence.Configurations;

// IdentityDbContext names its tables/indexes EXPLICITLY ("AspNetUsers", "UserNameIndex").
// Explicit configuration beats naming conventions, so UseSnakeCaseNamingConvention() leaves
// them PascalCase (→ double quotes in every Postgres query). We rename them here; this runs
// after base.OnModelCreating, so our names win.
internal sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.ToTable("users");

        // HasIndex on the same column returns Identity's existing index, so this renames it.
        builder.HasIndex(u => u.NormalizedUserName).HasDatabaseName("ix_users_normalized_user_name");
        builder.HasIndex(u => u.NormalizedEmail).HasDatabaseName("ix_users_normalized_email");
    }
}
