using Evently.Common.Application.Email;
using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Payments.Application.Abstractions.Customers;
using Evently.Modules.Payments.Application.Abstractions.Organizations;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.IntegrationEvents.Payments;

namespace Evently.Modules.Payments.Application.Payments.RefundPayment;

internal sealed class PaymentPartiallyRefundedDomainEventHandler(
    IPaymentGatewayResolver gatewayResolver,
    IPaymentRepository paymentRepository,
    ICustomerReplicaStore customerReplicaStore,
    ISellerStore sellerStore,
    IEmailSender emailSender,
    IEventBus eventBus)
    : DomainEventHandler<PaymentPartiallyRefundedDomainEvent>
{
    public override async Task Handle(PaymentPartiallyRefundedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        await GatewayRefund.ExecuteAsync(
            new RefundContext(gatewayResolver, paymentRepository, customerReplicaStore, sellerStore, emailSender),
            domainEvent.PaymentId,
            domainEvent.PaymentConnectionId,
            domainEvent.Provider,
            domainEvent.TransactionReference,
            domainEvent.RefundAmount,
            domainEvent.Currency,
            domainEvent.RefundId,
            cancellationToken);

        await eventBus.PublishAsync(
            new PaymentRefundedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                domainEvent.PaymentId,
                domainEvent.OrderId,
                domainEvent.OrganizationId,
                domainEvent.RefundId,
                domainEvent.RefundAmount,
                domainEvent.TotalAmountRefunded,
                domainEvent.PaymentAmount,
                domainEvent.Currency,
                domainEvent.PaymentConnectionId,
                domainEvent.PlatformFeeCollected,
                isFullyRefunded: false,
                domainEvent.RefundedAtUtc),
            cancellationToken);
    }
}
