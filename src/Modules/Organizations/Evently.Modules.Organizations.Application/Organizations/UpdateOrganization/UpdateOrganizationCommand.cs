using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Application.Abstractions.Organizations;

namespace Evently.Modules.Organizations.Application.Organizations.UpdateOrganization;

public sealed record UpdateOrganizationCommand(Guid ActorId, Guid OrganizationId, string Name, string? Description)
    : ICommand, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageMembers;
}
