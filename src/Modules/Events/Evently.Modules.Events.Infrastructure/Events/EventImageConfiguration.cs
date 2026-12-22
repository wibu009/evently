using Evently.Common.Domain.Design;
using Evently.Modules.Events.Domain.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Events.Infrastructure.Events;

internal sealed class EventImageConfiguration : IEntityTypeConfiguration<EventImage>
{
    public void Configure(EntityTypeBuilder<EventImage> builder)
    {
        builder.HasKey(i => i.Id);

        // The domain assigns the id. Without this EF treats a new gallery item (non-empty Guid key, added through the
        // event's collection) as an existing row, issues an UPDATE, and every "add media" failed with a concurrency error.
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.HasOne<Event>()
            .WithMany(e => e.Images)
            .HasForeignKey(i => i.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(i => i.ImageUrl).HasMaxLength(500).IsRequired();
        builder.Property(i => i.Kind).HasDefaultValue(EventMediaKind.Image);
        builder.Property(i => i.ExternalId).HasMaxLength(32);
        builder.Property(i => i.Caption).HasMaxLength(140);

        builder.HasIndex(i => i.EventId);
    }
}
