using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Application.Messaging;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.IntegrationEvents.Events;

namespace Evently.Modules.Events.Application.Events.CreateEvent;

internal sealed class EventCreatedDomainEventHandler(
    IEventRepository eventRepository,
    IEventBus eventBus)
    : DomainEventHandler<EventCreatedDomainEvent>
{
    public override async Task Handle(EventCreatedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        Event? @event = await eventRepository.GetAsync(domainEvent.EventId, cancellationToken)
            ?? throw new EventlyException(nameof(EventCreatedDomainEventHandler), EventErrors.NotFound(domainEvent.EventId));

        await eventBus.PublishAsync(
            new EventCreatedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                @event.Id,
                @event.OrganizationId,
                @event.StartAtUtc,
                @event.EndAtUtc),
            cancellationToken);
    }
}
