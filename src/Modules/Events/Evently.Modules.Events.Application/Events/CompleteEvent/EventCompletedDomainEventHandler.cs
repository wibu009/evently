using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.IntegrationEvents.Events;

namespace Evently.Modules.Events.Application.Events.CompleteEvent;

internal sealed class EventCompletedDomainEventHandler(IEventBus eventBus)
    : DomainEventHandler<EventCompletedDomainEvent>
{
    public override Task Handle(EventCompletedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        eventBus.PublishAsync(
            new EventCompletedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                domainEvent.EventId),
            cancellationToken);
}
