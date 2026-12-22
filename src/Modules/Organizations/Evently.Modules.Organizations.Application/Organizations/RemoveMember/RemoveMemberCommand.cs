using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Application.Abstractions.Organizations;

namespace Evently.Modules.Organizations.Application.Organizations.RemoveMember;

public sealed record RemoveMemberCommand(Guid ActorId, Guid OrganizationId, Guid MemberId) : ICommand<MemberChangeResponse>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageMembers;
}
