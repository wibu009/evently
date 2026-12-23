using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Tickets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Ticketing.Infrastructure.Refunds;

internal sealed class OrderRefundConfiguration : IEntityTypeConfiguration<OrderRefund>
{
    public void Configure(EntityTypeBuilder<OrderRefund> builder)
    {
        builder.ToTable("order_refunds");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.Currency).HasMaxLength(3);

        builder.Property(r => r.Reason).HasMaxLength(OrderRefund.MaxTextLength);

        builder.Property(r => r.DecisionNote).HasMaxLength(OrderRefund.MaxTextLength);

        builder.HasOne<Order>().WithMany().HasForeignKey(r => r.OrderId);

        builder.HasMany(r => r.Tickets).WithOne().HasForeignKey(t => t.RefundId);

        // One open request per order, even when a buyer presses the button twice.
        builder.HasIndex(r => r.OrderId).IsUnique().HasFilter("status = 0").HasDatabaseName("ix_order_refunds_open_request");

        builder.HasIndex(r => new { r.OrderId, r.CreatedAtUtc });

        builder.HasIndex(r => new { r.OrganizationId, r.Status, r.CreatedAtUtc });
    }
}

internal sealed class OrderRefundTicketConfiguration : IEntityTypeConfiguration<OrderRefundTicket>
{
    public void Configure(EntityTypeBuilder<OrderRefundTicket> builder)
    {
        builder.ToTable("order_refund_tickets");

        builder.HasKey(t => new { t.RefundId, t.TicketId });

        builder.HasOne<Ticket>().WithMany().HasForeignKey(t => t.TicketId);

        // A ticket is paid back once, whatever the code above does.
        builder.HasIndex(t => t.TicketId).IsUnique().HasFilter("returned").HasDatabaseName("ix_order_refund_tickets_returned_once");
    }
}
