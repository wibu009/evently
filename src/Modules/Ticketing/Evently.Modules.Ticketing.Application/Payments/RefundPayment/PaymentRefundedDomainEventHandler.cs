using Evently.Common.Application.Messaging;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Domain.Payments;

namespace Evently.Modules.Ticketing.Application.Payments.RefundPayment;

/// <summary>
/// Moves the money back. Runs from the outbox after the refund was recorded, so it is retried
/// until the gateway accepts it; the refund id makes every retry the same gateway refund.
/// </summary>
internal sealed class PaymentRefundedDomainEventHandler(IPaymentGateway paymentGateway)
    : DomainEventHandler<PaymentRefundedDomainEvent>
{
    public override Task Handle(PaymentRefundedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        GatewayRefund.ExecuteAsync(
            paymentGateway,
            domainEvent.Provider,
            domainEvent.TransactionReference,
            domainEvent.RefundAmount,
            domainEvent.Currency,
            domainEvent.RefundId,
            cancellationToken);
}
