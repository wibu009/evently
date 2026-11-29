using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.TicketTypes.UpdateTicketTypePrice;

public sealed record UpdateTicketTypePriceCommand(Guid ActorId, Guid TicketTypeId, decimal Price) : ICommand, ITicketTypeScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageEvents;
}
