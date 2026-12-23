using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Ticketing.Infrastructure.Payments;

internal sealed class OrderPaymentReplicaConfiguration : IEntityTypeConfiguration<OrderPaymentReplica>
{
    public void Configure(EntityTypeBuilder<OrderPaymentReplica> builder)
    {
        builder.ToTable("payments");

        builder.HasKey(p => p.Id);

        builder.HasOne<Order>().WithMany().HasForeignKey(p => p.OrderId);

        builder.Property(p => p.TransactionReference).HasMaxLength(100).IsRequired(false);

        builder.Property(p => p.CheckoutUrl).HasMaxLength(1000).IsRequired(false);
        builder.Property(p => p.QrCodeData).HasMaxLength(2000).IsRequired(false);

        builder.Property(p => p.Currency).HasMaxLength(3);

        builder.Property(p => p.Status).IsRequired();

        builder.Property(p => p.FailureReason).HasMaxLength(500);
        builder.Property(p => p.LastFailedAttemptReference).HasMaxLength(200);

        builder.Property(p => p.Provider).HasMaxLength(20).HasDefaultValue("fake").IsRequired();
        builder.Property(p => p.FailedAttempts).HasDefaultValue(0);

        builder.Property(p => p.DisputeOpen).HasDefaultValue(false);

        builder.HasIndex(p => p.PaymentConnectionId);

        builder.HasIndex(p => new { p.PaymentConnectionId, p.TransactionReference })
            .IsUnique()
            .AreNullsDistinct(false)
            .HasFilter("transaction_reference IS NOT NULL");
    }
}
