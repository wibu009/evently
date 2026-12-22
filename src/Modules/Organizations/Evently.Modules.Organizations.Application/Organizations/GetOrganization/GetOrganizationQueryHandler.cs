using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Domain.Organizations;

namespace Evently.Modules.Organizations.Application.Organizations.GetOrganization;

internal sealed class GetOrganizationQueryHandler(IOrganizationRepository organizationRepository)
    : IQueryHandler<GetOrganizationQuery, OrganizationResponse>
{
    public async Task<Result<OrganizationResponse>> Handle(GetOrganizationQuery request, CancellationToken cancellationToken)
    {
        Organization? organization = await organizationRepository.GetAsync(request.OrganizationId, cancellationToken);
        if (organization is null)
        {
            return Result.Failure<OrganizationResponse>(OrganizationErrors.NotFound(request.OrganizationId));
        }

        OrganizationRole role = organization.RoleOf(request.ActorId) ?? OrganizationRole.DoorStaff;
        bool canSeeMembers = role.Allows(OrganizationCapability.ManageMembers);

        return new OrganizationResponse(
            organization.Id,
            organization.Name,
            organization.Slug,
            organization.Description,
            organization.Status.ToString(),
            role.ToString(),
            [.. OrganizationRoles.CapabilitiesOf(role).Select(c => c.ToString())],
            canSeeMembers
                ? [.. organization.Members
                    .OrderBy(m => m.Role)
                    .ThenBy(m => m.Email, StringComparer.Ordinal)
                    .Select(m => new OrganizationMemberResponse(
                        m.Id,
                        m.UserId,
                        m.Email,
                        m.Role.ToString(),
                        m.UserId is null,
                        m.OwnerExitAtUtc is { } at ? new OwnerExitResponse(at, m.OwnerExitRole?.ToString()) : null))]
                : [],
            organization.CanSellPaidTickets,
            organization.Layout.ToString(),
            organization.Typeface.ToString(),
            organization.Texture.ToString(),
            organization.SurfaceStyle.ToString(),
            organization.CornerStyle.ToString(),
            organization.OrnamentStyle.ToString(),
            organization.HeadlineStyle.ToString(),
            organization.EventListStyle.ToString(),
            organization.AccentColor,
            organization.BackgroundColor,
            organization.ForegroundColor,
            organization.DarkAccentColor,
            organization.DarkBackgroundColor,
            organization.DarkForegroundColor,
            organization.Tagline,
            organization.HeroBannerUrl,
            organization.LogoUrl,
            organization.WebsiteUrl,
            organization.Location);
    }
}
