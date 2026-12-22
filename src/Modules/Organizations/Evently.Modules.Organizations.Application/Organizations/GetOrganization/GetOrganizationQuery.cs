using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Application.Abstractions.Organizations;

#pragma warning disable CA1054 // Organization URLs are transported as validated strings by design.

namespace Evently.Modules.Organizations.Application.Organizations.GetOrganization;

public sealed record GetOrganizationQuery(Guid ActorId, Guid OrganizationId) : IQuery<OrganizationResponse>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.View;
}

public sealed record OrganizationResponse(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    string Status,
    string MyRole,
    IReadOnlyList<string> MyCapabilities,
    IReadOnlyList<OrganizationMemberResponse> Members,
    bool CanSellPaidTickets,
    string Layout,
    string Typeface,
    string Texture,
    string SurfaceStyle,
    string CornerStyle,
    string OrnamentStyle,
    string HeadlineStyle,
    string EventListStyle,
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
    string? Location);

public sealed record OrganizationMemberResponse(Guid MemberId, Guid? UserId, string Email, string Role, bool Pending, OwnerExitResponse? OwnerExit);

/// <summary>An owner who is about to be removed (<c>Role</c> null) or to get another role.</summary>
public sealed record OwnerExitResponse(DateTime AtUtc, string? Role);
