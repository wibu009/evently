using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.IntegrationEvents.Payments;

namespace Evently.Modules.Payments.Application.Payments.IntegrationEventPublishers;

internal sealed class PaymentSucceededDomainEventHandler(IEventBus eventBus)
    : DomainEventHandler<PaymentSucceededDomainEvent>
{
    public override Task Handle(PaymentSucceededDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        eventBus.PublishAsync(
            new PaymentSucceededIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                domainEvent.PaymentId,
                domainEvent.OrderId,
                domainEvent.OrganizationId,
                domainEvent.Provider,
                domainEvent.PaymentConnectionId,
                domainEvent.TransactionReference,
                domainEvent.Amount,
                domainEvent.PlatformFeeCollected,
                domainEvent.Currency,
                domainEvent.PaidAtUtc),
            cancellationToken);
}
