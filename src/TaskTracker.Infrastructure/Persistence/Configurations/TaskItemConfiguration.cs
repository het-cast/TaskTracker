using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskTracker.Domain.Entities;

namespace TaskTracker.Infrastructure.Persistence.Configurations;

internal sealed class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Title).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Description).HasMaxLength(2000);

        // Store the enum as text ("InProgress"), not a number (1).
        // Readable in SQL, and safe if someone reorders the enum.
        builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);

        // Many-to-many using a join table EF manages for us (no join entity class needed).
        // We name the table and columns explicitly instead of accepting EF's defaults.
        builder
            .HasMany(t => t.Tags)
            .WithMany(tag => tag.TaskItems)
            .UsingEntity<Dictionary<string, object>>(
                "task_item_tags",
                right =>
                    right
                        .HasOne<Tag>()
                        .WithMany()
                        .HasForeignKey("tag_id")
                        .OnDelete(DeleteBehavior.Cascade),
                left =>
                    left.HasOne<TaskItem>()
                        .WithMany()
                        .HasForeignKey("task_item_id")
                        .OnDelete(DeleteBehavior.Cascade)
            );
    }
}
