using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.IntegrationEvents.Payments;

namespace Evently.Modules.Payments.Application.Payments.RefundPayment;

/// <summary>Tells the other services about a refund once its money is on the way, or owed by the seller.</summary>
internal sealed class PublishRefundOnPaymentRefundBookedDomainEventHandler(
    IPaymentRepository paymentRepository,
    IPaymentRefundRepository refundRepository,
    IEventBus eventBus)
    : DomainEventHandler<PaymentRefundBookedDomainEvent>
{
    public override async Task Handle(PaymentRefundBookedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        (Payment payment, PaymentRefund refund) = await RefundLookup.GetAsync(paymentRepository, refundRepository, domainEvent.RefundId, cancellationToken);

        // Refunds still waiting for the gateway are not announced yet, so they do not count: otherwise the first of two
        // refunds would already close the order.
        IReadOnlyList<PaymentRefund> refunds = await refundRepository.GetForPaymentAsync(payment.Id, cancellationToken);
        decimal waiting = refunds.Where(r => r.Status == PaymentRefundStatus.Pending).Sum(r => r.Amount);
        decimal total = (payment.AmountRefunded ?? decimal.Zero) - waiting;

        await eventBus.PublishAsync(
            new PaymentRefundedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                payment.Id,
                payment.OrderId,
                payment.OrganizationId,
                refund.Id,
                refund.Amount,
                total,
                payment.Amount,
                payment.Currency,
                payment.PaymentConnectionId,
                payment.PlatformFeeCollected,
                isFullyRefunded: total >= payment.Amount,
                domainEvent.BookedAtUtc,
                (int)refund.Status,
                (int)refund.Source),
            cancellationToken);
    }
}

internal sealed class NotifyOnPaymentRefundBookedDomainEventHandler(
    IPaymentRepository paymentRepository,
    IPaymentRefundRepository refundRepository,
    RefundEmails emails)
    : DomainEventHandler<PaymentRefundBookedDomainEvent>
{
    public override async Task Handle(PaymentRefundBookedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        (Payment payment, PaymentRefund refund) = await RefundLookup.GetAsync(paymentRepository, refundRepository, domainEvent.RefundId, cancellationToken);
        if (refund.Status == PaymentRefundStatus.SellerMustPay)
        {
            await emails.SellerMustPayAsync(payment, refund, reminder: false, cancellationToken);
        }
    }
}

internal sealed class PublishOnPaymentRefundStatusChangedDomainEventHandler(
    IPaymentRepository paymentRepository,
    IPaymentRefundRepository refundRepository,
    IEventBus eventBus)
    : DomainEventHandler<PaymentRefundStatusChangedDomainEvent>
{
    public override async Task Handle(PaymentRefundStatusChangedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        (Payment payment, PaymentRefund refund) = await RefundLookup.GetAsync(paymentRepository, refundRepository, domainEvent.RefundId, cancellationToken);

        await eventBus.PublishAsync(
            new PaymentRefundStatusChangedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                refund.Id,
                payment.Id,
                payment.OrderId,
                (int)domainEvent.Status),
            cancellationToken);
    }
}

internal sealed class NotifyOnPaymentRefundStatusChangedDomainEventHandler(
    IPaymentRepository paymentRepository,
    IPaymentRefundRepository refundRepository,
    RefundEmails emails)
    : DomainEventHandler<PaymentRefundStatusChangedDomainEvent>
{
    public override async Task Handle(PaymentRefundStatusChangedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        (Payment payment, PaymentRefund refund) = await RefundLookup.GetAsync(paymentRepository, refundRepository, domainEvent.RefundId, cancellationToken);

        switch (domainEvent.Status)
        {
            case PaymentRefundStatus.SellerMustPay:
                await emails.SellerMustPayAsync(payment, refund, reminder: false, cancellationToken);
                break;
            case PaymentRefundStatus.SellerPaid:
                await emails.SellerPaidAsync(payment, refund, cancellationToken);
                break;
            default:
                break;
        }
    }
}

internal sealed class PublishOnPaymentDisputeChangedDomainEventHandler(IPaymentRepository paymentRepository, IEventBus eventBus)
    : DomainEventHandler<PaymentDisputeChangedDomainEvent>
{
    public override async Task Handle(PaymentDisputeChangedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        Payment payment = await RefundLookup.GetPaymentAsync(paymentRepository, domainEvent.PaymentId, cancellationToken);

        await eventBus.PublishAsync(
            new PaymentDisputeChangedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                payment.Id,
                payment.OrderId,
                domainEvent.Status == PaymentDisputeStatus.Open),
            cancellationToken);
    }
}

internal sealed class NotifyOnPaymentDisputeChangedDomainEventHandler(IPaymentRepository paymentRepository, RefundEmails emails)
    : DomainEventHandler<PaymentDisputeChangedDomainEvent>
{
    public override async Task Handle(PaymentDisputeChangedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        if (domainEvent.Status == PaymentDisputeStatus.Open)
        {
            Payment payment = await RefundLookup.GetPaymentAsync(paymentRepository, domainEvent.PaymentId, cancellationToken);
            await emails.DisputeOpenedAsync(payment, cancellationToken);
        }
    }
}

internal static class RefundLookup
{
    internal static async Task<(Payment Payment, PaymentRefund Refund)> GetAsync(
        IPaymentRepository paymentRepository,
        IPaymentRefundRepository refundRepository,
        Guid refundId,
        CancellationToken cancellationToken)
    {
        PaymentRefund refund = await refundRepository.GetAsync(refundId, cancellationToken)
            ?? throw new InvalidOperationException($"Refund {refundId} is missing.");

        return (await GetPaymentAsync(paymentRepository, refund.PaymentId, cancellationToken), refund);
    }

    internal static async Task<Payment> GetPaymentAsync(IPaymentRepository paymentRepository, Guid paymentId, CancellationToken cancellationToken) =>
        await paymentRepository.GetAsync(paymentId, cancellationToken)
            ?? throw new InvalidOperationException($"Payment {paymentId} is missing.");
}
