using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.IntegrationEvents.Events;

namespace Evently.Modules.Events.Application.Events.TakedownEvent;

internal sealed class EventTakenDownDomainEventHandler(IEventBus eventBus)
    : DomainEventHandler<EventTakenDownDomainEvent>
{
    public override Task Handle(EventTakenDownDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        eventBus.PublishAsync(
            new EventTakenDownIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                domainEvent.EventId,
                domainEvent.PublicNotice,
                domainEvent.SuspendOrganization,
                domainEvent.BlacklistIdentities,
                domainEvent.ModeratorId,
                domainEvent.ReasonCode),
            cancellationToken);
}
