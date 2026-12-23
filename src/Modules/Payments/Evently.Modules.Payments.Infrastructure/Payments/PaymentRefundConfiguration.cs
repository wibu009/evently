using Evently.Modules.Payments.Domain.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Payments.Infrastructure.Payments;

internal sealed class PaymentRefundConfiguration : IEntityTypeConfiguration<PaymentRefund>
{
    public void Configure(EntityTypeBuilder<PaymentRefund> builder)
    {
        builder.ToTable("payment_refunds", table => table.HasCheckConstraint("ck_payment_refunds_amount", "amount > 0"));

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.Currency).HasMaxLength(3);
        builder.Property(r => r.ProviderReference).HasMaxLength(100);
        builder.Property(r => r.FailureReason).HasMaxLength(300);

        // The retry worker and a webhook may reach the same refund at once: the second writer fails and tries again.
        builder.Property<uint>("xmin").IsRowVersion();

        builder.HasOne<Payment>().WithMany().HasForeignKey(r => r.PaymentId);

        // One gateway refund or dispute is booked once, however often it is reported.
        builder.HasIndex(r => new { r.PaymentId, r.ProviderReference }).IsUnique().HasFilter("provider_reference IS NOT NULL");
        builder.HasIndex(r => r.NextActionAtUtc).HasFilter("next_action_at_utc IS NOT NULL");
    }
}
