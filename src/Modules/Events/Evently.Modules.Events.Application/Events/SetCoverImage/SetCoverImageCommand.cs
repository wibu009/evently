using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Events.SetCoverImage;

public sealed record SetCoverImageCommand(Guid ActorId, Guid EventId, Guid ImageId) : ICommand, IEventScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageEvents;
}
