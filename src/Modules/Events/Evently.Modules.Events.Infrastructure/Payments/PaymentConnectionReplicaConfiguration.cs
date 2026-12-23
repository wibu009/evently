using Evently.Modules.Events.Domain.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Events.Infrastructure.Payments;

internal sealed class PaymentConnectionReplicaConfiguration : IEntityTypeConfiguration<PaymentConnectionReplica>
{
    public void Configure(EntityTypeBuilder<PaymentConnectionReplica> builder)
    {
        builder.ToTable("payment_connections");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.SupportedCurrencies).HasMaxLength(100);

        builder.HasIndex(c => new { c.OrganizationId, c.Status });
    }
}
