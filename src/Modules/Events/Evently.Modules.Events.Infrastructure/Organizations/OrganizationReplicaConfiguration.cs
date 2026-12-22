using Evently.Common.Domain.Design;
using Evently.Modules.Events.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Events.Infrastructure.Organizations;

internal sealed class OrganizationReplicaConfiguration : IEntityTypeConfiguration<OrganizationReplica>
{
    public void Configure(EntityTypeBuilder<OrganizationReplica> builder)
    {
        builder.ToTable("organizations");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();

        builder.Property(o => o.Name).HasMaxLength(120);
        builder.Property(o => o.Slug).HasMaxLength(40);
        builder.Property(o => o.Description).HasMaxLength(1000);
        builder.HasIndex(o => o.Slug).IsUnique();

        builder.Property(o => o.Layout).HasDefaultValue(EventPageLayout.Poster);
        builder.Property(o => o.Typeface).HasDefaultValue(EventTypeface.Grotesk);
        builder.Property(o => o.Texture).HasDefaultValue(EventTexture.Grain);
        builder.Property(o => o.SurfaceStyle).HasDefaultValue(EventSurfaceStyle.Poster);
        builder.Property(o => o.CornerStyle).HasDefaultValue(EventCornerStyle.Rounded);
        builder.Property(o => o.OrnamentStyle).HasDefaultValue(EventOrnamentStyle.None);
        builder.Property(o => o.HeadlineStyle).HasDefaultValue(EventHeadlineStyle.Uppercase);
        builder.Property(o => o.EventListStyle).HasDefaultValue(OrganizationEventListStyle.Grid);
        builder.Property(o => o.AccentColor).HasMaxLength(7);
        builder.Property(o => o.BackgroundColor).HasMaxLength(7);
        builder.Property(o => o.ForegroundColor).HasMaxLength(7);
        builder.Property(o => o.DarkAccentColor).HasMaxLength(7);
        builder.Property(o => o.DarkBackgroundColor).HasMaxLength(7);
        builder.Property(o => o.DarkForegroundColor).HasMaxLength(7);
        builder.Property(o => o.Tagline).HasMaxLength(140);
        builder.Property(o => o.HeroBannerUrl).HasMaxLength(500);
        builder.Property(o => o.LogoUrl).HasMaxLength(500);
        builder.Property(o => o.WebsiteUrl).HasMaxLength(500);
        builder.Property(o => o.Location).HasMaxLength(120);

        builder.Property(o => o.SellerLegalName).HasMaxLength(200);
        builder.Property(o => o.SellerCountryCode).HasMaxLength(2);
        builder.Property(o => o.SellerTaxId).HasMaxLength(40);
        builder.Property(o => o.SellerAddress).HasMaxLength(300);
        builder.Property(o => o.SellerBillingEmail).HasMaxLength(254);
        builder.Property(o => o.SellerTimeZone).HasMaxLength(64);
        builder.Property(o => o.SellerAgreementVersion).HasMaxLength(20);
    }
}

internal sealed class OrganizationMembershipReplicaConfiguration : IEntityTypeConfiguration<OrganizationMembershipReplica>
{
    public void Configure(EntityTypeBuilder<OrganizationMembershipReplica> builder)
    {
        builder.ToTable("organization_members");

        builder.HasKey(m => new { m.UserId, m.OrganizationId });
        builder.HasIndex(m => m.OrganizationId);
        builder.HasIndex(m => m.UserId);
    }
}

internal sealed class SellerAgreementReplicaConfiguration : IEntityTypeConfiguration<SellerAgreementReplica>
{
    public void Configure(EntityTypeBuilder<SellerAgreementReplica> builder)
    {
        builder.ToTable("organization_seller_agreements");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.Version).HasMaxLength(20);
        builder.Property(a => a.AgreementTextSha256).HasMaxLength(64);
        builder.Property(a => a.ClientIp).HasMaxLength(64);
        builder.Property(a => a.UserAgent).HasMaxLength(400);
        builder.Property(a => a.SellerSnapshot).HasColumnType("jsonb");
        builder.HasIndex(a => new { a.OrganizationId, a.AcceptedAtUtc });
    }
}
