using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Events.Domain.TicketTypes;
using Evently.Modules.Events.IntegrationEvents.TicketTypes;

namespace Evently.Modules.Events.Application.TicketTypes.UpdateTicketTypeDetails;

internal sealed class TicketTypeOrderLimitChangedDomainEventHandler(IEventBus eventBus)
    : DomainEventHandler<TicketTypeOrderLimitChangedDomainEvent>
{
    public override async Task Handle(TicketTypeOrderLimitChangedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        await eventBus.PublishAsync(
            new TicketTypeOrderLimitChangedIntegrationEvent(domainEvent.Id, domainEvent.OccurredOnUtc, domainEvent.TicketTypeId, domainEvent.MaxPerOrder),
            cancellationToken);
}
