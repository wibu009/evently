#pragma warning disable CA1054, CA1056 // Replica URLs mirror validated strings replicated from Organizations.

using Evently.Common.Domain;
using Evently.Common.Domain.Design;
using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Events.Domain.Organizations;

/// <summary>
/// Read-only replica of an organization owned by <c>Evently.Modules.Organizations</c>, projected into
/// <c>events.organizations</c> for discovery pages, moderation queues, and sales-limit checks.
/// </summary>
public sealed class OrganizationReplica
{
    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Slug { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public OrganizationStatus Status { get; private set; }

    public DateTime? VerificationRequestedAtUtc { get; private set; }

    public EventPageLayout Layout { get; private set; }

    public EventTypeface Typeface { get; private set; }

    public EventTexture Texture { get; private set; }

    public EventSurfaceStyle SurfaceStyle { get; private set; }

    public EventCornerStyle CornerStyle { get; private set; }

    public EventOrnamentStyle OrnamentStyle { get; private set; }

    public EventHeadlineStyle HeadlineStyle { get; private set; }

    public OrganizationEventListStyle EventListStyle { get; private set; }

    public string? AccentColor { get; private set; }

    public string? BackgroundColor { get; private set; }

    public string? ForegroundColor { get; private set; }

    public string? DarkAccentColor { get; private set; }

    public string? DarkBackgroundColor { get; private set; }

    public string? DarkForegroundColor { get; private set; }

    public string? Tagline { get; private set; }

    public string? HeroBannerUrl { get; private set; }

    public string? LogoUrl { get; private set; }

    public string? WebsiteUrl { get; private set; }

    public string? Location { get; private set; }

    public int? SellerEntityType { get; private set; }

    public string? SellerLegalName { get; private set; }

    public string? SellerCountryCode { get; private set; }

    public string? SellerTaxId { get; private set; }

    public string? SellerAddress { get; private set; }

    public string? SellerBillingEmail { get; private set; }

    public bool? SellerVatRegistered { get; private set; }

    public string? SellerTimeZone { get; private set; }

    public string? SellerAgreementVersion { get; private set; }

    public DateTime? SellerUpdatedAtUtc { get; private set; }

    public DateTime ChangedAtUtc { get; private set; }
}

/// <summary>
/// Read-only replica of an organization membership owned by <c>Evently.Modules.Organizations</c>;
/// removed members remain as tombstones (<see cref="IsMember"/> = false).
/// </summary>
public sealed class OrganizationMembershipReplica
{
    public Guid OrganizationId { get; private set; }

    public Guid UserId { get; private set; }

    public OrganizationRole Role { get; private set; }

    public bool IsMember { get; private set; }

    public DateTime ChangedAtUtc { get; private set; }
}

/// <summary>Append-only replica of accepted seller agreements kept in <c>events.organization_seller_agreements</c> for legal evidence bundles.</summary>
public sealed class SellerAgreementReplica
{
    public Guid Id { get; private set; }

    public Guid OrganizationId { get; private set; }

    public string Version { get; private set; } = string.Empty;

    public string AgreementTextSha256 { get; private set; } = string.Empty;

    public Guid AcceptedBy { get; private set; }

    public DateTime AcceptedAtUtc { get; private set; }

    public string? ClientIp { get; private set; }

    public string? UserAgent { get; private set; }

    public string SellerSnapshot { get; private set; } = "{}";
}

public interface IOrganizationReplicaStore
{
    Task UpsertProfileAsync(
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
        CancellationToken cancellationToken = default);

    Task UpsertMembershipAsync(
        Guid organizationId,
        Guid userId,
        OrganizationRole role,
        bool isMember,
        DateTime changedAtUtc,
        CancellationToken cancellationToken = default);

    Task UpdateStatusAsync(
        Guid organizationId,
        OrganizationStatus status,
        DateTime changedAtUtc,
        CancellationToken cancellationToken = default);

    Task UpdateSellerAsync(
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
        CancellationToken cancellationToken = default);

    Task InsertSellerAgreementAsync(
        Guid acceptanceId,
        Guid organizationId,
        string version,
        string agreementTextSha256,
        Guid acceptedBy,
        DateTime acceptedAtUtc,
        string? clientIp,
        string? userAgent,
        string sellerSnapshotJson,
        CancellationToken cancellationToken = default);
}

public static class OrganizationErrors
{
    public static Error NotFound(Guid organizationId) =>
        Error.NotFound("Organizations.NotFound", $"Organization with id {organizationId} not found");

    public static readonly Error Suspended = Error.Problem("Organizations.Suspended", "This organization is suspended");

    public static Error LiveEventLimit(int max) => Error.Problem(
        "Organizations.LiveEventLimit",
        $"Your current plan runs up to {max} events on sale at a time. Publish this one when another ends, or ask Evently to verify your organization.");

    public static Error PaidValueLimit(decimal max, decimal remaining, string currency) => Error.Problem(
        "Organizations.PaidValueLimit",
        $"Your current plan puts up to {max:N0} {currency} of paid tickets on sale per event ({remaining:N0} {currency} left for this one). Free tickets don't count. Ask Evently to verify your organization to lift this.");

    public static readonly Error SellerNotReady = Error.Problem(
        "Organizations.SellerNotReady",
        "Paid tickets need the seller's legal details and the accepted seller agreement (Studio → Legal & tax)");

    public static readonly Error AccessDenied = OrganizationAccess.Denied;
}
