using Evently.Common.Application.Exceptions;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Revenue.RecordRefund;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Domain.Refunds;
using MediatR;

namespace Evently.Modules.Ticketing.Application.Refunds.Notifications;

/// <summary>Repeats the request to Payments until it is taken; usually the refunding command already got through.</summary>
internal sealed class SendToPaymentsOnRefundStartedDomainEventHandler(IOrderRefundRepository refundRepository, OrderRefunder refunder)
    : DomainEventHandler<OrderRefundStartedDomainEvent>
{
    public override async Task Handle(OrderRefundStartedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        if (await refundRepository.GetAsync(domainEvent.RefundId, cancellationToken) is not { } refund)
        {
            return;
        }

        Result sent = await refunder.HandOverAsync(refund, cancellationToken);
        if (sent.IsFailure)
        {
            throw new EventlyException(nameof(OrderRefunder), sent.Error);
        }
    }
}

/// <summary>Tickets given back without money never come back from Payments, so their count is booked here.</summary>
internal sealed class RecordReturnsOnRefundStartedDomainEventHandler(
    IOrderRefundRepository refundRepository,
    IOrderPaymentReplicaStore paymentReplicaStore,
    ISender sender)
    : DomainEventHandler<OrderRefundStartedDomainEvent>
{
    public override async Task Handle(OrderRefundStartedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        if (await refundRepository.GetAsync(domainEvent.RefundId, cancellationToken) is not { Amount: decimal.Zero } refund)
        {
            return;
        }

        OrderPaymentReplica? payment = await paymentReplicaStore.GetForOrderAsync(refund.OrderId, cancellationToken);
        Result recorded = await sender.Send(
            new RecordRefundCommand(payment?.Id, refund.Id, decimal.Zero, OrderId: refund.OrderId),
            cancellationToken);
        if (recorded.IsFailure)
        {
            throw new EventlyException(nameof(RecordRefundCommand), recorded.Error);
        }
    }
}

internal sealed class NotifyOnRefundRequestedDomainEventHandler(RefundNotices notices) : DomainEventHandler<OrderRefundRequestedDomainEvent>
{
    public override Task Handle(OrderRefundRequestedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        notices.RequestedAsync(domainEvent.RefundId, cancellationToken);
}

internal sealed class NotifyOnRefundDeclinedDomainEventHandler(RefundNotices notices) : DomainEventHandler<OrderRefundDeclinedDomainEvent>
{
    public override Task Handle(OrderRefundDeclinedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        notices.DeclinedAsync(domainEvent.RefundId, cancellationToken);
}

internal sealed class NotifyOnRefundStartedDomainEventHandler(RefundNotices notices) : DomainEventHandler<OrderRefundStartedDomainEvent>
{
    public override Task Handle(OrderRefundStartedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        notices.StartedAsync(domainEvent.RefundId, cancellationToken);
}

internal sealed class NotifyOnRefundCompletedDomainEventHandler(RefundNotices notices) : DomainEventHandler<OrderRefundCompletedDomainEvent>
{
    public override Task Handle(OrderRefundCompletedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        notices.CompletedAsync(domainEvent.RefundId, cancellationToken);
}
