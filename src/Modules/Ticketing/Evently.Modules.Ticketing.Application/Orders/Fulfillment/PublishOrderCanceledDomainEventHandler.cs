using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;

namespace Evently.Modules.Ticketing.Application.Orders.Fulfillment;

/// <summary>Reports a fulfilment fact to the order saga (dispatched from the outbox, so it is never lost).</summary>
internal sealed class PublishOrderCanceledDomainEventHandler(IEventBus eventBus) : DomainEventHandler<OrderCanceledDomainEvent>
{
    public override Task Handle(OrderCanceledDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        eventBus.PublishAsync(
            new OrderReleasedIntegrationEvent(domainEvent.Id, domainEvent.OccurredOnUtc, domainEvent.OrderId, "Canceled"),
            cancellationToken);
}
