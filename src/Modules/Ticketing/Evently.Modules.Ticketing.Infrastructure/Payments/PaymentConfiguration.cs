using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Ticketing.Infrastructure.Payments;

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.HasKey(p => p.Id);

        builder.HasOne<Order>().WithMany().HasForeignKey(p => p.OrderId);

        builder.Property(p => p.TransactionReference).HasMaxLength(100).IsRequired(false);

        builder.Property(p => p.CheckoutUrl).HasMaxLength(1000).IsRequired(false);
        builder.Property(p => p.QrCodeData).HasMaxLength(2000).IsRequired(false);

        builder.Property(p => p.Currency).HasMaxLength(3);

        builder.Property(p => p.Status).IsRequired();

        builder.Property(p => p.FailureReason).HasMaxLength(500);
        builder.Property(p => p.LastFailedAttemptReference).HasMaxLength(200);

        // Rows created before gateways were pluggable were charged by the fake gateway.
        builder.Property(p => p.Provider).HasMaxLength(20).HasDefaultValue("fake").IsRequired();
        builder.Property(p => p.FailedAttempts).HasDefaultValue(0);

        builder.HasIndex(p => p.PaymentConnectionId);

        // Null until the customer opens a gateway session; then the PaymentIntent id.
        // Gateway ids are unique per merchant account, not globally. NULLS NOT DISTINCT makes the platform gateway's
        // payments (no connection) unique too; payments without a gateway session yet are left out.
        builder.HasIndex(p => new { p.PaymentConnectionId, p.TransactionReference })
            .IsUnique()
            .AreNullsDistinct(false)
            .HasFilter("transaction_reference IS NOT NULL");
    }
}
