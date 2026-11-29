using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.IntegrationEvents.Events;

namespace Evently.Modules.Events.Application.Moderation;

internal sealed class EventReviewClearedDomainEventHandler(IEventBus eventBus)
    : DomainEventHandler<EventReviewClearedDomainEvent>
{
    public override Task Handle(EventReviewClearedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        eventBus.PublishAsync(
            new EventReviewClearedIntegrationEvent(domainEvent.Id, domainEvent.OccurredOnUtc, domainEvent.EventId),
            cancellationToken);
}
