using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Events.PublishEvent;

public sealed record PublishEventCommand(Guid ActorId, Guid EventId) : ICommand, IEventScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageEvents;
}
