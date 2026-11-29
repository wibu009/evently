using Evently.Common.Application.Email;
using Evently.Common.Application.Messaging;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Domain.Customers;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Domain.Payments;

namespace Evently.Modules.Ticketing.Application.Payments.RefundPayment;

/// <summary>
/// Moves the money back. Runs from the outbox after the refund was recorded, so it is retried
/// until the gateway accepts it; the refund id makes every retry the same gateway refund.
/// </summary>
internal sealed class PaymentRefundedDomainEventHandler(
    IPaymentGatewayResolver gatewayResolver,
    IPaymentRepository paymentRepository,
    IOrderRepository orderRepository,
    ICustomerRepository customerRepository,
    ISellerStore sellerStore,
    IEmailSender emailSender)
    : DomainEventHandler<PaymentRefundedDomainEvent>
{
    public override Task Handle(PaymentRefundedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        GatewayRefund.ExecuteAsync(
            new RefundContext(gatewayResolver, paymentRepository, orderRepository, customerRepository, sellerStore, emailSender),
            domainEvent.PaymentId,
            domainEvent.PaymentConnectionId,
            domainEvent.Provider,
            domainEvent.TransactionReference,
            domainEvent.RefundAmount,
            domainEvent.Currency,
            domainEvent.RefundId,
            cancellationToken);
}
