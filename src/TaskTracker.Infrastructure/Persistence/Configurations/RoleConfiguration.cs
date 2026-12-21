using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskTracker.Application.Common.Security;

namespace TaskTracker.Infrastructure.Persistence.Configurations;

// Roles are reference data the app can't work without, so they ship WITH the schema
// (HasData → INSERTs in the migration), in every environment, not via a startup seeder.
internal sealed class RoleConfiguration : IEntityTypeConfiguration<IdentityRole<Guid>>
{
    // Fixed values on purpose. HasData diffs these between migrations: a Guid.NewGuid() or a
    // random ConcurrencyStamp here would make EVERY future migration "update" the roles.
    private static readonly Guid AdminRoleId = new("01940000-0000-7000-8000-000000000001");
    private static readonly Guid UserRoleId = new("01940000-0000-7000-8000-000000000002");

    public void Configure(EntityTypeBuilder<IdentityRole<Guid>> builder)
    {
        // snake_case names instead of Identity's explicit "AspNetRoles" / "RoleNameIndex"
        // (see ApplicationUserConfiguration for why the convention doesn't cover them).
        builder.ToTable("roles");
        builder.HasIndex(r => r.NormalizedName).HasDatabaseName("ix_roles_normalized_name");

        builder.HasData(
            new IdentityRole<Guid>
            {
                Id = AdminRoleId,
                Name = Roles.Admin,
                NormalizedName = Roles.Admin.ToUpperInvariant(),
                ConcurrencyStamp = "a1b2c3d4-0000-0000-0000-000000000001",
            },
            new IdentityRole<Guid>
            {
                Id = UserRoleId,
                Name = Roles.User,
                NormalizedName = Roles.User.ToUpperInvariant(),
                ConcurrencyStamp = "a1b2c3d4-0000-0000-0000-000000000002",
            }
        );
    }
}
