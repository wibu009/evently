using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Design;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Application.Abstractions.Organizations;

#pragma warning disable CA1054 // Organization URLs are transported as strings and validated by the domain.

namespace Evently.Modules.Organizations.Application.Organizations.UpdateOrganizationAppearance;

public sealed record UpdateOrganizationAppearanceCommand(
    Guid ActorId,
    Guid OrganizationId,
    EventPageLayout Layout,
    EventTypeface Typeface,
    EventTexture Texture,
    EventSurfaceStyle SurfaceStyle,
    EventCornerStyle CornerStyle,
    EventOrnamentStyle OrnamentStyle,
    EventHeadlineStyle HeadlineStyle,
    OrganizationEventListStyle EventListStyle,
    string? AccentColor,
    string? BackgroundColor,
    string? ForegroundColor,
    string? DarkAccentColor,
    string? DarkBackgroundColor,
    string? DarkForegroundColor,
    string? Tagline,
    string? HeroBannerUrl,
    string? LogoUrl,
    string? WebsiteUrl,
    string? Location) : ICommand, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageMembers;
}
