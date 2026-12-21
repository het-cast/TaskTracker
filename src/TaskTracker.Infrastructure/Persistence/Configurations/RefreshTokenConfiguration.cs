using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskTracker.Infrastructure.Identity;

namespace TaskTracker.Infrastructure.Persistence.Configurations;

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.HasKey(t => t.Id);

        // SHA-256 as hex = exactly 64 characters.
        builder.Property(t => t.TokenHash).HasMaxLength(64).IsRequired();

        // Every refresh/logout looks a token up by its hash → unique index (also guarantees
        // no two rows share a token).
        builder.HasIndex(t => t.TokenHash).IsUnique();

        builder
            .HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
