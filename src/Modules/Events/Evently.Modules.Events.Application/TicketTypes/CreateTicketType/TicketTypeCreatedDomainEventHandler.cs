using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.TicketTypes;
using Evently.Modules.Events.IntegrationEvents.TicketTypes;

namespace Evently.Modules.Events.Application.TicketTypes.CreateTicketType;

internal sealed class TicketTypeCreatedDomainEventHandler(
    ITicketTypeRepository ticketTypeRepository,
    IEventRepository eventRepository,
    IEventBus eventBus)
    : DomainEventHandler<TicketTypeCreatedDomainEvent>
{
    public override async Task Handle(TicketTypeCreatedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        TicketType? tier = await ticketTypeRepository.GetAsync(domainEvent.TicketTypeId, cancellationToken);
        Event? @event = tier is null ? null : await eventRepository.GetAsync(tier.EventId, cancellationToken);

        // Publishing sends every tier the event has by then, so a draft has nothing to announce.
        if (tier is null || @event is not { Status: EventStatus.Published })
        {
            return;
        }

        await eventBus.PublishAsync(
            new TicketTypeAddedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                new TicketTypeModel
                {
                    Id = tier.Id,
                    EventId = tier.EventId,
                    Name = tier.Name,
                    Price = tier.Price,
                    Currency = tier.Currency,
                    Quantity = tier.Quantity,
                    MaxPerOrder = tier.MaxPerOrder
                }),
            cancellationToken);
    }
}
