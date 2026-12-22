using Evently.Common.Domain.Design;
using Evently.Modules.Organizations.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Organizations.Infrastructure.Organizations;

internal sealed class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Name).HasMaxLength(Organization.MaxNameLength).IsRequired();
        builder.Property(o => o.Slug).HasMaxLength(40).IsRequired();
        builder.HasIndex(o => o.Slug).IsUnique();
        builder.Property(o => o.Description).HasMaxLength(1000);

        builder.Property(o => o.Layout).HasDefaultValue(EventPageLayout.Poster);
        builder.Property(o => o.Typeface).HasDefaultValue(EventTypeface.Grotesk);
        builder.Property(o => o.Texture).HasDefaultValue(EventTexture.Grain);
        builder.Property(o => o.SurfaceStyle).HasDefaultValue(EventSurfaceStyle.Poster);
        builder.Property(o => o.CornerStyle).HasDefaultValue(EventCornerStyle.Rounded);
        builder.Property(o => o.OrnamentStyle).HasDefaultValue(EventOrnamentStyle.None);
        builder.Property(o => o.HeadlineStyle).HasDefaultValue(EventHeadlineStyle.Uppercase);
        builder.Property(o => o.EventListStyle).HasDefaultValue(OrganizationEventListStyle.Grid);
        builder.Property(o => o.AccentColor).HasMaxLength(7).IsRequired(false);
        builder.Property(o => o.BackgroundColor).HasMaxLength(7).IsRequired(false);
        builder.Property(o => o.ForegroundColor).HasMaxLength(7).IsRequired(false);
        builder.Property(o => o.DarkAccentColor).HasMaxLength(7).IsRequired(false);
        builder.Property(o => o.DarkBackgroundColor).HasMaxLength(7).IsRequired(false);
        builder.Property(o => o.DarkForegroundColor).HasMaxLength(7).IsRequired(false);
        builder.Property(o => o.Tagline).HasMaxLength(EventPageDesign.MaxTaglineLength).IsRequired(false);
        builder.Property(o => o.HeroBannerUrl).HasMaxLength(EventMedia.MaxUrlLength).IsRequired(false);
        builder.Property(o => o.LogoUrl).HasMaxLength(EventMedia.MaxUrlLength).IsRequired(false);
        builder.Property(o => o.WebsiteUrl).HasMaxLength(EventMedia.MaxUrlLength).IsRequired(false);
        builder.Property(o => o.Location).HasMaxLength(OrganizationPageDesign.MaxLocationLength).IsRequired(false);

        builder.OwnsOne(o => o.Seller, seller =>
        {
            seller.Property(s => s.EntityType).HasColumnName("seller_entity_type");
            seller.Property(s => s.LegalName).HasColumnName("seller_legal_name").HasMaxLength(SellerProfile.MaxLegalNameLength);
            seller.Property(s => s.CountryCode).HasColumnName("seller_country_code").HasMaxLength(2);
            seller.Property(s => s.TaxId).HasColumnName("seller_tax_id").HasMaxLength(SellerProfile.MaxTaxIdLength);
            seller.Property(s => s.Address).HasColumnName("seller_address").HasMaxLength(SellerProfile.MaxAddressLength);
            seller.Property(s => s.BillingEmail).HasColumnName("seller_billing_email").HasMaxLength(SellerProfile.MaxEmailLength);
            seller.Property(s => s.VatRegistered).HasColumnName("seller_vat_registered");
            seller.Property(s => s.TimeZone).HasColumnName("seller_time_zone").HasMaxLength(64);
        });

        builder.Property(o => o.SellerAgreementVersion).HasMaxLength(20);
        builder.Property(o => o.SellerAgreementAcceptedFromIp).HasMaxLength(64);

        builder.HasMany(o => o.Members)
            .WithOne()
            .HasForeignKey(m => m.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(o => o.Members).HasField("_members").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
