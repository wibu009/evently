using Evently.Modules.Events.Domain.Categories;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Events.Infrastructure.Events;

internal sealed class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(e => e.CategoryId);

        builder.Property(e => e.HeroBannerUrl).HasMaxLength(500).IsRequired(false);

        builder.Property(e => e.AccentColor).HasMaxLength(7).IsRequired(false);
        builder.Property(e => e.BackgroundColor).HasMaxLength(7).IsRequired(false);
        builder.Property(e => e.ForegroundColor).HasMaxLength(7).IsRequired(false);
        builder.Property(e => e.Tagline).HasMaxLength(140).IsRequired(false);
        builder.Property(e => e.VenueName).HasMaxLength(120).IsRequired(false);
        builder.Property(e => e.VenueMapUrl).HasMaxLength(500).IsRequired(false);
        builder.Property(e => e.TakedownReasonCode).HasMaxLength(60).IsRequired(false);
        builder.Property(e => e.TakedownPublicNotice).HasMaxLength(500).IsRequired(false);
        builder.Property(e => e.TakedownLegalBasisRef).HasMaxLength(120).IsRequired(false);
        builder.Property(e => e.FlagReason).HasMaxLength(300).IsRequired(false);

        builder.HasOne<Organization>().WithMany().HasForeignKey(e => e.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(e => new { e.OrganizationId, e.StartAtUtc });
        builder.HasIndex(e => new { e.Status, e.StartAtUtc, e.Id });
        builder.HasIndex(e => new { e.Status, e.PublishedAtUtc });
        builder.HasIndex(e => e.FlaggedForReview);
        builder.Property(e => e.Layout).HasDefaultValue(EventPageLayout.Poster);
        builder.Property(e => e.Typeface).HasDefaultValue(EventTypeface.Grotesk);
        builder.Property(e => e.Texture).HasDefaultValue(EventTexture.Grain);

        builder.HasMany(e => e.Images)
            .WithOne()
            .HasForeignKey(i => i.EventId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
