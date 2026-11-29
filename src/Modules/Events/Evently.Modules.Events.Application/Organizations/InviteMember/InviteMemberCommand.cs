using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Organizations.InviteMember;

public sealed record InviteMemberCommand(Guid ActorId, Guid OrganizationId, string Email, OrganizationRole Role)
    : ICommand<Guid>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageMembers;
}
