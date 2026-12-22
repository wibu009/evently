using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Domain.Design;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Infrastructure.Organizations;

internal sealed class OrganizationReplicaStore(IDbConnectionFactory dbConnectionFactory) : IOrganizationReplicaStore
{
    public async Task UpsertProfileAsync(
        Guid organizationId,
        string name,
        string slug,
        string? description,
        OrganizationStatus status,
        DateTime? verificationRequestedAtUtc,
        EventPageLayout layout,
        EventTypeface typeface,
        EventTexture texture,
        EventSurfaceStyle surfaceStyle,
        EventCornerStyle cornerStyle,
        EventOrnamentStyle ornamentStyle,
        EventHeadlineStyle headlineStyle,
        OrganizationEventListStyle eventListStyle,
        string? accentColor,
        string? backgroundColor,
        string? foregroundColor,
        string? darkAccentColor,
        string? darkBackgroundColor,
        string? darkForegroundColor,
        string? tagline,
        string? heroBannerUrl,
        string? logoUrl,
        string? websiteUrl,
        string? location,
        DateTime changedAtUtc,
        CancellationToken cancellationToken = default)
    {
        const string sql =
            """
            INSERT INTO events.organizations (
                id, name, slug, description, status, verification_requested_at_utc,
                layout, typeface, texture, surface_style, corner_style, ornament_style, headline_style, event_list_style,
                accent_color, background_color, foreground_color, dark_accent_color, dark_background_color, dark_foreground_color,
                tagline, hero_banner_url, logo_url, website_url, location, changed_at_utc)
            VALUES (
                @OrganizationId, @Name, @Slug, @Description, @Status, @VerificationRequestedAtUtc,
                @Layout, @Typeface, @Texture, @SurfaceStyle, @CornerStyle, @OrnamentStyle, @HeadlineStyle, @EventListStyle,
                @AccentColor, @BackgroundColor, @ForegroundColor, @DarkAccentColor, @DarkBackgroundColor, @DarkForegroundColor,
                @Tagline, @HeroBannerUrl, @LogoUrl, @WebsiteUrl, @Location, @ChangedAtUtc)
            ON CONFLICT (id) DO UPDATE
            SET name = EXCLUDED.name,
                slug = EXCLUDED.slug,
                description = EXCLUDED.description,
                status = EXCLUDED.status,
                verification_requested_at_utc = EXCLUDED.verification_requested_at_utc,
                layout = EXCLUDED.layout,
                typeface = EXCLUDED.typeface,
                texture = EXCLUDED.texture,
                surface_style = EXCLUDED.surface_style,
                corner_style = EXCLUDED.corner_style,
                ornament_style = EXCLUDED.ornament_style,
                headline_style = EXCLUDED.headline_style,
                event_list_style = EXCLUDED.event_list_style,
                accent_color = EXCLUDED.accent_color,
                background_color = EXCLUDED.background_color,
                foreground_color = EXCLUDED.foreground_color,
                dark_accent_color = EXCLUDED.dark_accent_color,
                dark_background_color = EXCLUDED.dark_background_color,
                dark_foreground_color = EXCLUDED.dark_foreground_color,
                tagline = EXCLUDED.tagline,
                hero_banner_url = EXCLUDED.hero_banner_url,
                logo_url = EXCLUDED.logo_url,
                website_url = EXCLUDED.website_url,
                location = EXCLUDED.location,
                changed_at_utc = EXCLUDED.changed_at_utc
            WHERE events.organizations.changed_at_utc <= EXCLUDED.changed_at_utc;
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                OrganizationId = organizationId,
                Name = name,
                Slug = slug,
                Description = description,
                Status = (int)status,
                VerificationRequestedAtUtc = verificationRequestedAtUtc,
                Layout = (int)layout,
                Typeface = (int)typeface,
                Texture = (int)texture,
                SurfaceStyle = (int)surfaceStyle,
                CornerStyle = (int)cornerStyle,
                OrnamentStyle = (int)ornamentStyle,
                HeadlineStyle = (int)headlineStyle,
                EventListStyle = (int)eventListStyle,
                AccentColor = accentColor,
                BackgroundColor = backgroundColor,
                ForegroundColor = foregroundColor,
                DarkAccentColor = darkAccentColor,
                DarkBackgroundColor = darkBackgroundColor,
                DarkForegroundColor = darkForegroundColor,
                Tagline = tagline,
                HeroBannerUrl = heroBannerUrl,
                LogoUrl = logoUrl,
                WebsiteUrl = websiteUrl,
                Location = location,
                ChangedAtUtc = changedAtUtc
            },
            cancellationToken: cancellationToken));
    }

    public async Task UpsertMembershipAsync(
        Guid organizationId,
        Guid userId,
        OrganizationRole role,
        bool isMember,
        DateTime changedAtUtc,
        CancellationToken cancellationToken = default)
    {
        const string sql =
            """
            INSERT INTO events.organization_members (organization_id, user_id, role, is_member, changed_at_utc)
            VALUES (@OrganizationId, @UserId, @Role, @IsMember, @ChangedAtUtc)
            ON CONFLICT (user_id, organization_id) DO UPDATE
            SET role = EXCLUDED.role,
                is_member = EXCLUDED.is_member,
                changed_at_utc = EXCLUDED.changed_at_utc
            WHERE events.organization_members.changed_at_utc < EXCLUDED.changed_at_utc;
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                OrganizationId = organizationId,
                UserId = userId,
                Role = (int)role,
                IsMember = isMember,
                ChangedAtUtc = changedAtUtc
            },
            cancellationToken: cancellationToken));
    }

    public async Task UpdateStatusAsync(
        Guid organizationId,
        OrganizationStatus status,
        DateTime changedAtUtc,
        CancellationToken cancellationToken = default)
    {
        const string sql =
            """
            UPDATE events.organizations
            SET status = @Status,
                changed_at_utc = GREATEST(changed_at_utc, @ChangedAtUtc)
            WHERE id = @OrganizationId AND changed_at_utc <= @ChangedAtUtc;
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { OrganizationId = organizationId, Status = (int)status, ChangedAtUtc = changedAtUtc },
            cancellationToken: cancellationToken));
    }

    public async Task UpdateSellerAsync(
        Guid organizationId,
        string organizationName,
        int entityType,
        string legalName,
        string countryCode,
        string? taxId,
        string address,
        string billingEmail,
        bool vatRegistered,
        string? acceptedAgreementVersion,
        string timeZone,
        DateTime changedAtUtc,
        CancellationToken cancellationToken = default)
    {
        const string sql =
            """
            UPDATE events.organizations
            SET name = @OrganizationName,
                seller_entity_type = @EntityType,
                seller_legal_name = @LegalName,
                seller_country_code = @CountryCode,
                seller_tax_id = @TaxId,
                seller_address = @Address,
                seller_billing_email = @BillingEmail,
                seller_vat_registered = @VatRegistered,
                seller_agreement_version = @AcceptedAgreementVersion,
                seller_time_zone = @TimeZone,
                seller_updated_at_utc = @ChangedAtUtc,
                changed_at_utc = GREATEST(changed_at_utc, @ChangedAtUtc)
            WHERE id = @OrganizationId;
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                OrganizationId = organizationId,
                OrganizationName = organizationName,
                EntityType = entityType,
                LegalName = legalName,
                CountryCode = countryCode,
                TaxId = taxId,
                Address = address,
                BillingEmail = billingEmail,
                VatRegistered = vatRegistered,
                AcceptedAgreementVersion = acceptedAgreementVersion,
                TimeZone = timeZone,
                ChangedAtUtc = changedAtUtc
            },
            cancellationToken: cancellationToken));
    }

    public async Task InsertSellerAgreementAsync(
        Guid acceptanceId,
        Guid organizationId,
        string version,
        string agreementTextSha256,
        Guid acceptedBy,
        DateTime acceptedAtUtc,
        string? clientIp,
        string? userAgent,
        string sellerSnapshotJson,
        CancellationToken cancellationToken = default)
    {
        const string sql =
            """
            INSERT INTO events.organization_seller_agreements (
                id, organization_id, version, agreement_text_sha256, accepted_by, accepted_at_utc, client_ip, user_agent, seller_snapshot)
            VALUES (
                @AcceptanceId, @OrganizationId, @Version, @AgreementTextSha256, @AcceptedBy, @AcceptedAtUtc, @ClientIp, @UserAgent, @SellerSnapshotJson::jsonb)
            ON CONFLICT (id) DO NOTHING;
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                AcceptanceId = acceptanceId,
                OrganizationId = organizationId,
                Version = version,
                AgreementTextSha256 = agreementTextSha256,
                AcceptedBy = acceptedBy,
                AcceptedAtUtc = acceptedAtUtc,
                ClientIp = clientIp,
                UserAgent = userAgent,
                SellerSnapshotJson = sellerSnapshotJson
            },
            cancellationToken: cancellationToken));
    }
}
