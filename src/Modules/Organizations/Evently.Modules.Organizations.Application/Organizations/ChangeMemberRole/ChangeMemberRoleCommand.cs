using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Application.Abstractions.Organizations;

namespace Evently.Modules.Organizations.Application.Organizations.ChangeMemberRole;

public sealed record ChangeMemberRoleCommand(Guid ActorId, Guid OrganizationId, Guid MemberId, OrganizationRole Role)
    : ICommand<MemberChangeResponse>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageMembers;
}
