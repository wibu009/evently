using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.IntegrationEvents.Events;

namespace Evently.Modules.Events.Application.Events.ChangeRefundPolicy;

internal sealed class EventRefundPolicyChangedDomainEventHandler(IEventBus eventBus)
    : DomainEventHandler<EventRefundPolicyChangedDomainEvent>
{
    public override Task Handle(EventRefundPolicyChangedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        eventBus.PublishAsync(
            new EventRefundPolicyChangedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                domainEvent.EventId,
                (int)domainEvent.RefundPolicy),
            cancellationToken);
}
