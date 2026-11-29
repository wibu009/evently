using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Organizations.GetOrganization;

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
    bool CanSellPaidTickets);

public sealed record OrganizationMemberResponse(Guid MemberId, Guid? UserId, string Email, string Role, bool Pending);
