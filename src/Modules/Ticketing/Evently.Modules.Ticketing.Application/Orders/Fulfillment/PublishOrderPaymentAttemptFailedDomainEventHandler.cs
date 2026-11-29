using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;

namespace Evently.Modules.Ticketing.Application.Orders.Fulfillment;

/// <summary>Reports a fulfilment fact to the order saga (dispatched from the outbox, so it is never lost).</summary>
internal sealed class PublishOrderPaymentAttemptFailedDomainEventHandler(IEventBus eventBus) : DomainEventHandler<PaymentAttemptFailedDomainEvent>
{
    public override Task Handle(PaymentAttemptFailedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        eventBus.PublishAsync(
            new OrderPaymentAttemptFailedIntegrationEvent(domainEvent.Id, domainEvent.OccurredOnUtc, domainEvent.OrderId, domainEvent.PaymentId, domainEvent.Reason, domainEvent.Attempts),
            cancellationToken);
}
