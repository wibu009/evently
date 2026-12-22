using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.IntegrationEvents.Payments;

namespace Evently.Modules.Payments.Application.Payments.IntegrationEventPublishers;

internal sealed class PaymentCanceledDomainEventHandler(IEventBus eventBus)
    : DomainEventHandler<PaymentCanceledDomainEvent>
{
    public override Task Handle(PaymentCanceledDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        eventBus.PublishAsync(
            new PaymentCanceledIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                domainEvent.PaymentId,
                domainEvent.OrderId,
                domainEvent.CanceledAtUtc),
            cancellationToken);
}
