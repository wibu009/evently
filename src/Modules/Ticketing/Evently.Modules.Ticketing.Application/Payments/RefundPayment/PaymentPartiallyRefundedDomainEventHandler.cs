using Evently.Common.Application.Messaging;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Domain.Payments;

namespace Evently.Modules.Ticketing.Application.Payments.RefundPayment;

internal sealed class PaymentPartiallyRefundedDomainEventHandler(IPaymentGateway paymentGateway)
    : DomainEventHandler<PaymentPartiallyRefundedDomainEvent>
{
    public override Task Handle(PaymentPartiallyRefundedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        GatewayRefund.ExecuteAsync(
            paymentGateway,
            domainEvent.Provider,
            domainEvent.TransactionReference,
            domainEvent.RefundAmount,
            domainEvent.Currency,
            domainEvent.RefundId,
            cancellationToken);
}
