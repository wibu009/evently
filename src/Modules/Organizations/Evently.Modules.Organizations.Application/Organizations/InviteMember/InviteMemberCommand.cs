using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Application.Abstractions.Organizations;

namespace Evently.Modules.Organizations.Application.Organizations.InviteMember;

public sealed record InviteMemberCommand(Guid ActorId, Guid OrganizationId, string Email, OrganizationRole Role)
    : ICommand<Guid>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageMembers;
}
