using Evently.Modules.Ticketing.Domain.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Ticketing.Infrastructure.Payments;

internal sealed class PaymentConnectionConfiguration : IEntityTypeConfiguration<PaymentConnection>
{
    public void Configure(EntityTypeBuilder<PaymentConnection> builder)
    {
        builder.ToTable("payment_connections");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.DisplayLabel).HasMaxLength(PaymentConnection.MaxLabelLength);
        builder.Property(c => c.SupportedCurrencies).HasMaxLength(100);
        builder.Property(c => c.PublishableKey).HasMaxLength(PaymentConnection.MaxPublishableKeyLength);
        builder.Property(c => c.KeyHint).HasMaxLength(PaymentConnection.MaxKeyHintLength);
        builder.Property(c => c.EncryptedCredentials).IsRequired();
        builder.Property(c => c.MerchantFingerprint).HasMaxLength(PaymentConnection.MaxFingerprintLength);
        builder.Property(c => c.LastError).HasMaxLength(PaymentConnection.MaxErrorLength);

        builder.Property(c => c.ExternalAccountId).HasMaxLength(PaymentConnection.MaxExternalAccountIdLength);
        builder.Property(c => c.PayoutDestination).HasMaxLength(PaymentConnection.MaxPayoutDestinationLength);

        builder.HasIndex(c => new { c.OrganizationId, c.Status });
        builder.HasIndex(c => c.ExternalAccountId).HasFilter("external_account_id IS NOT NULL");
    }
}
