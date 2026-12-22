using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.IntegrationEvents.Payments;

namespace Evently.Modules.Payments.Application.Payments.IntegrationEventPublishers;

internal sealed class PaymentAttemptFailedDomainEventHandler(IEventBus eventBus)
    : DomainEventHandler<PaymentAttemptFailedDomainEvent>
{
    public override Task Handle(PaymentAttemptFailedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        eventBus.PublishAsync(
            new PaymentAttemptFailedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                domainEvent.PaymentId,
                domainEvent.OrderId,
                domainEvent.Reason,
                domainEvent.Attempts),
            cancellationToken);
}
