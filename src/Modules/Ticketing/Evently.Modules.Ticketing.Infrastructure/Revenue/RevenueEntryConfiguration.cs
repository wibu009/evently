using Evently.Modules.Ticketing.Domain.Revenue;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Ticketing.Infrastructure.Revenue;

internal sealed class RevenueEntryConfiguration : IEntityTypeConfiguration<RevenueEntry>
{
    public void Configure(EntityTypeBuilder<RevenueEntry> builder)
    {
        builder.ToTable("revenue_ledger");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Currency).HasMaxLength(3);

        // One line per order item per sale/refund: replays can never double-book.
        builder.HasIndex(e => new { e.SourceId, e.OrderItemId }).IsUnique();

        builder.HasIndex(e => new { e.OrganizationId, e.OccurredAtUtc });

        builder.HasIndex(e => e.OrderId);
    }
}
