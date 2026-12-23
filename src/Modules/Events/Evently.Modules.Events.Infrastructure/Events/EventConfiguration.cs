using Evently.Common.Domain.Design;
using Evently.Common.Domain.Refunds;
using Evently.Modules.Events.Domain.Categories;
using Evently.Modules.Events.Domain.Events;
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
        builder.Property(e => e.DarkAccentColor).HasMaxLength(7).IsRequired(false);
        builder.Property(e => e.DarkBackgroundColor).HasMaxLength(7).IsRequired(false);
        builder.Property(e => e.DarkForegroundColor).HasMaxLength(7).IsRequired(false);
        builder.Property(e => e.Tagline).HasMaxLength(140).IsRequired(false);
        builder.Property(e => e.VenueName).HasMaxLength(120).IsRequired(false);
        builder.Property(e => e.VenueMapUrl).HasMaxLength(500).IsRequired(false);
        builder.Property(e => e.TakedownReasonCode).HasMaxLength(60).IsRequired(false);
        builder.Property(e => e.TakedownPublicNotice).HasMaxLength(500).IsRequired(false);
        builder.Property(e => e.TakedownLegalBasisRef).HasMaxLength(120).IsRequired(false);
        builder.Property(e => e.FlagReason).HasMaxLength(300).IsRequired(false);

        // A concurrency token: prices, limits and gateways were checked in the currency the handler read. If it changed in
        // the meantime, publishing must fail instead of putting unchecked prices on sale.
        builder.Property(e => e.Currency).HasMaxLength(3).IsConcurrencyToken();

        // Likewise for the status: what a draft may still change (refund policy, currency) must not slip in while it is published.
        builder.Property(e => e.Status).IsConcurrencyToken();

        // Events from before the policy existed let buyers cancel at any time: they keep the closest policy to that.
        builder.Property(e => e.RefundPolicy).HasDefaultValue(RefundPolicy.OneDay).HasSentinel((RefundPolicy)(-1));

        builder.HasIndex(e => new { e.OrganizationId, e.StartAtUtc });
        builder.HasIndex(e => new { e.Status, e.StartAtUtc, e.Id });
        builder.HasIndex(e => new { e.Status, e.PublishedAtUtc });
        builder.HasIndex(e => e.FlaggedForReview);
        builder.Property(e => e.Layout).HasDefaultValue(EventPageLayout.Poster);
        builder.Property(e => e.Typeface).HasDefaultValue(EventTypeface.Grotesk);
        builder.Property(e => e.Texture).HasDefaultValue(EventTexture.Grain);
        builder.Property(e => e.SurfaceStyle).HasDefaultValue(EventSurfaceStyle.Poster);
        builder.Property(e => e.CornerStyle).HasDefaultValue(EventCornerStyle.Rounded);
        builder.Property(e => e.OrnamentStyle).HasDefaultValue(EventOrnamentStyle.None);
        builder.Property(e => e.HeadlineStyle).HasDefaultValue(EventHeadlineStyle.Uppercase);

        builder.HasMany(e => e.Images)
            .WithOne()
            .HasForeignKey(i => i.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        // The page sections travel with the event as one JSON document; the array order is the page order.
        builder.OwnsMany(e => e.ContentBlocks, blocks =>
        {
            blocks.ToJson();
            blocks.OwnsMany(b => b.Items);
            blocks.Navigation(b => b.Items).HasField("_items").UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        builder.Navigation(e => e.ContentBlocks).HasField("_contentBlocks").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
