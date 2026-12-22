using Evently.Modules.Ticketing.Domain.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Ticketing.Infrastructure.Payments;

internal sealed class PaymentConnectionReplicaConfiguration : IEntityTypeConfiguration<PaymentConnectionReplica>
{
    public void Configure(EntityTypeBuilder<PaymentConnectionReplica> builder)
    {
        builder.ToTable("payment_connections");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.Provider).HasMaxLength(20).IsRequired();
        builder.Property(c => c.SupportedCurrencies).HasMaxLength(100);

        builder.HasIndex(c => new { c.OrganizationId, c.Status });
    }
}
