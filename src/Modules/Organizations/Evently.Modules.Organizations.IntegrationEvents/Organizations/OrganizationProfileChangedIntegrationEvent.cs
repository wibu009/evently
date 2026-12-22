#pragma warning disable CA1054 // Organizer-supplied URLs are transported as validated strings.

using Evently.Common.Application.EventBus;
using Evently.Common.Domain.Design;
using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Organizations.IntegrationEvents.Organizations;

/// <summary>
/// Published whenever an organization is created or its public profile, landing page appearance, or verification
/// request changes. Events replicates these fields into <c>events.organizations</c> for discovery and limits.
/// </summary>
public sealed class OrganizationProfileChangedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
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
    string? location)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid OrganizationId { get; init; } = organizationId;

    public string Name { get; init; } = name;

    public string Slug { get; init; } = slug;

    public string? Description { get; init; } = description;

    public OrganizationStatus Status { get; init; } = status;

    public DateTime? VerificationRequestedAtUtc { get; init; } = verificationRequestedAtUtc;

    public EventPageLayout Layout { get; init; } = layout;

    public EventTypeface Typeface { get; init; } = typeface;

    public EventTexture Texture { get; init; } = texture;

    public EventSurfaceStyle SurfaceStyle { get; init; } = surfaceStyle;

    public EventCornerStyle CornerStyle { get; init; } = cornerStyle;

    public EventOrnamentStyle OrnamentStyle { get; init; } = ornamentStyle;

    public EventHeadlineStyle HeadlineStyle { get; init; } = headlineStyle;

    public OrganizationEventListStyle EventListStyle { get; init; } = eventListStyle;

    public string? AccentColor { get; init; } = accentColor;

    public string? BackgroundColor { get; init; } = backgroundColor;

    public string? ForegroundColor { get; init; } = foregroundColor;

    public string? DarkAccentColor { get; init; } = darkAccentColor;

    public string? DarkBackgroundColor { get; init; } = darkBackgroundColor;

    public string? DarkForegroundColor { get; init; } = darkForegroundColor;

    public string? Tagline { get; init; } = tagline;

    public string? HeroBannerUrl { get; init; } = heroBannerUrl;

    public string? LogoUrl { get; init; } = logoUrl;

    public string? WebsiteUrl { get; init; } = websiteUrl;

    public string? Location { get; init; } = location;
}
