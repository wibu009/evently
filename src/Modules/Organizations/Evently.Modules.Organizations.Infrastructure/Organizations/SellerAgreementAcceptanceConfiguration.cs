using Evently.Modules.Organizations.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Organizations.Infrastructure.Organizations;

internal sealed class SellerAgreementAcceptanceConfiguration : IEntityTypeConfiguration<SellerAgreementAcceptance>
{
    public void Configure(EntityTypeBuilder<SellerAgreementAcceptance> builder)
    {
        // Append-only: the migration installs a trigger that rejects UPDATE and DELETE on this table.
        builder.ToTable("organization_seller_agreements");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.Version).HasMaxLength(20);
        builder.Property(a => a.AgreementTextSha256).HasMaxLength(64);
        builder.Property(a => a.ClientIp).HasMaxLength(64);
        builder.Property(a => a.UserAgent).HasMaxLength(400);
        builder.Property(a => a.SellerSnapshot).HasColumnType("jsonb");

        builder.HasOne<Organization>().WithMany().HasForeignKey(a => a.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(a => new { a.OrganizationId, a.AcceptedAtUtc });
    }
}
