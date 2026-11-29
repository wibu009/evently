using Evently.Modules.Ticketing.Domain.Revenue;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Ticketing.Infrastructure.Revenue;

internal sealed class SellerFeeAccountConfiguration : IEntityTypeConfiguration<SellerFeeAccount>
{
    public void Configure(EntityTypeBuilder<SellerFeeAccount> builder)
    {
        builder.ToTable("seller_fee_accounts");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        builder.Property(a => a.Currency).HasMaxLength(3);
        builder.Property(a => a.CreditBalance).HasPrecision(18, 2);
        builder.Property(a => a.UnpaidFeeBalance).HasPrecision(18, 2);

        builder.HasIndex(a => new { a.OrganizationId, a.Currency }).IsUnique();
    }
}

internal sealed class FeeSettlementConfiguration : IEntityTypeConfiguration<FeeSettlement>
{
    public void Configure(EntityTypeBuilder<FeeSettlement> builder)
    {
        builder.ToTable("fee_settlements");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.Currency).HasMaxLength(3);
        builder.Property(s => s.Amount).HasPrecision(18, 2);
        builder.Property(s => s.Reference).HasMaxLength(120);

        builder.HasIndex(s => new { s.OrganizationId, s.OccurredAtUtc });
    }
}
