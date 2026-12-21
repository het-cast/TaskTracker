using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TaskTracker.Infrastructure.Persistence.Configurations;

// Identity's five supporting tables only need a snake_case table name each. One class
// implementing five IEntityTypeConfiguration<T> interfaces (ApplyConfigurationsFromAssembly
// applies every one) beats five one-line files. A deliberate exception to "one file per entity".
internal sealed class IdentityJoinTablesConfiguration
    : IEntityTypeConfiguration<IdentityUserRole<Guid>>,
        IEntityTypeConfiguration<IdentityUserClaim<Guid>>,
        IEntityTypeConfiguration<IdentityUserLogin<Guid>>,
        IEntityTypeConfiguration<IdentityUserToken<Guid>>,
        IEntityTypeConfiguration<IdentityRoleClaim<Guid>>
{
    // The FKs to roles get explicit names: the naming plugin derives FK names from the
    // principal table at the time the FK is discovered, which is still "AspNetRoles" here.
    public void Configure(EntityTypeBuilder<IdentityUserRole<Guid>> builder)
    {
        builder.ToTable("user_roles");
        builder
            .HasOne<IdentityRole<Guid>>()
            .WithMany()
            .HasForeignKey(ur => ur.RoleId)
            .HasConstraintName("fk_user_roles_roles_role_id");
    }

    public void Configure(EntityTypeBuilder<IdentityUserClaim<Guid>> builder) =>
        builder.ToTable("user_claims");

    public void Configure(EntityTypeBuilder<IdentityUserLogin<Guid>> builder) =>
        builder.ToTable("user_logins");

    public void Configure(EntityTypeBuilder<IdentityUserToken<Guid>> builder) =>
        builder.ToTable("user_tokens");

    public void Configure(EntityTypeBuilder<IdentityRoleClaim<Guid>> builder)
    {
        builder.ToTable("role_claims");
        builder
            .HasOne<IdentityRole<Guid>>()
            .WithMany()
            .HasForeignKey(rc => rc.RoleId)
            .HasConstraintName("fk_role_claims_roles_role_id");
    }
}
