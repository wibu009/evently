using Evently.Modules.Ticketing.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Ticketing.Infrastructure.Organizations;

internal sealed class SellerReplicaConfiguration : IEntityTypeConfiguration<SellerReplica>
{
    public void Configure(EntityTypeBuilder<SellerReplica> builder)
    {
        builder.ToTable("sellers");

        builder.HasKey(s => s.OrganizationId);
        builder.Property(s => s.OrganizationName).HasMaxLength(120);
        builder.Property(s => s.LegalName).HasMaxLength(200);
        builder.Property(s => s.CountryCode).HasMaxLength(2);
        builder.Property(s => s.TaxId).HasMaxLength(40);
        builder.Property(s => s.Address).HasMaxLength(300);
        builder.Property(s => s.BillingEmail).HasMaxLength(254);
        builder.Property(s => s.AcceptedAgreementVersion).HasMaxLength(20);
        builder.Property(s => s.TimeZone).HasMaxLength(64).HasDefaultValue("UTC");
    }
}
