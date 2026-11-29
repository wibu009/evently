using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;

namespace Evently.Modules.Ticketing.Application.Orders.Fulfillment;

/// <summary>Reports a fulfilment fact to the order saga (dispatched from the outbox, so it is never lost).</summary>
internal sealed class PublishOrderTicketsIssuedDomainEventHandler(IEventBus eventBus) : DomainEventHandler<OrderTicketsIssuedDomainEvent>
{
    public override Task Handle(OrderTicketsIssuedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        eventBus.PublishAsync(
            new OrderTicketsIssuedIntegrationEvent(domainEvent.Id, domainEvent.OccurredOnUtc, domainEvent.OrderId),
            cancellationToken);
}
