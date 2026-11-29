using Evently.Modules.Ticketing.Presentation.Orders.Fulfillment;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Ticketing.Infrastructure.Orders.Fulfillment;

/// <summary>
/// Saga state lives in PostgreSQL next to the orders it describes, so it survives restarts
/// and can be joined when reading an order.
/// </summary>
internal sealed class OrderFulfillmentStateConfiguration : IEntityTypeConfiguration<OrderFulfillmentState>
{
    public void Configure(EntityTypeBuilder<OrderFulfillmentState> builder)
    {
        builder.ToTable("order_fulfillments");

        builder.HasKey(s => s.CorrelationId);
        builder.Property(s => s.CorrelationId).ValueGeneratedNever();

        builder.Property(s => s.CurrentState).HasMaxLength(64).IsRequired();
        builder.Property(s => s.LastPaymentFailure).HasMaxLength(500);
        builder.Property(s => s.CancellationReason).HasMaxLength(300);

        // PostgreSQL's xmin system column: optimistic concurrency without an extra column.
        builder.Property(s => s.RowVersion).IsRowVersion();

        builder.HasIndex(s => s.CurrentState);
        builder.HasIndex(s => s.CustomerId);
    }
}
