using System.Data.Common;
using Evently.Common.Application.Clock;
using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Refunds;
using Evently.Modules.Ticketing.Application.Revenue.RecordRefund;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Tickets;
using Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;
using MediatR;

namespace Evently.Modules.Ticketing.Application.Payments.SyncReplicas;

public enum RefundSource
{
    Evently = 0,

    /// <summary>The seller refunded in the payment gateway's own dashboard.</summary>
    Gateway = 1,

    /// <summary>The buyer won a chargeback.</summary>
    Dispute = 2
}

/// <summary>Payments booked a refund: one Ticketing asked for, or one it hears of for the first time.</summary>
public sealed record ApplyPaymentRefundedCommand(
    Guid PaymentId,
    Guid OrderId,
    Guid RefundId,
    decimal RefundAmount,
    decimal TotalAmountRefunded,
    bool IsFullyRefunded,
    DateTime RefundedAtUtc,
    bool SellerMustPay = false,
    RefundSource Source = RefundSource.Evently) : ICommand;

internal sealed class ApplyPaymentRefundedCommandHandler(
    IOrderPaymentReplicaStore replicaStore,
    IOrderRefundRepository refundRepository,
    OrderRefunder refunder,
    IUnitOfWork unitOfWork,
    ISender sender,
    IEventBus eventBus,
    IDateTimeProvider dateTimeProvider)
    : ICommandHandler<ApplyPaymentRefundedCommand>
{
    public async Task<Result> Handle(ApplyPaymentRefundedCommand request, CancellationToken cancellationToken)
    {
        bool closedBeforePayment;
        await using (DbTransaction transaction = await unitOfWork.BeginTransactionAsync(cancellationToken))
        {
            RefundableOrder? current = await refunder.LockAsync(request.OrderId, cancellationToken);
            await replicaStore.ApplyRefundAsync(
                request.PaymentId,
                request.OrderId,
                request.TotalAmountRefunded,
                request.IsFullyRefunded,
                request.RefundedAtUtc,
                cancellationToken);
            if (current is null)
            {
                return Result.Success();
            }

            Result booked = await BookAsync(request, current, cancellationToken);
            if (booked.IsFailure)
            {
                return booked;
            }

            closedBeforePayment = current.Order.Status is OrderStatus.Expired or OrderStatus.Canceled;
            await refunder.CommitAsync(transaction, cancellationToken);
        }

        // After the refund's own record: the ledger reads from it which tickets were given back.
        if (request.RefundId != Guid.Empty && request.RefundAmount > decimal.Zero)
        {
            Result ledgerResult = await sender.Send(
                new RecordRefundCommand(request.PaymentId, request.RefundId, request.RefundAmount, request.Source),
                cancellationToken);
            if (ledgerResult.IsFailure)
            {
                return ledgerResult;
            }
        }

        if (request.IsFullyRefunded && closedBeforePayment)
        {
            await eventBus.PublishAsync(
                new OrderRefundedIntegrationEvent(Guid.CreateVersion7(), dateTimeProvider.UtcNow, request.OrderId),
                cancellationToken);
        }

        return Result.Success();
    }

    private async Task<Result> BookAsync(ApplyPaymentRefundedCommand request, RefundableOrder current, CancellationToken cancellationToken)
    {
        if (current.Refunds.FirstOrDefault(r => r.Id == request.RefundId) is { } known)
        {
            known.ApplyPayment(request.RefundAmount, request.SellerMustPay, dateTimeProvider.UtcNow);

            return Result.Success();
        }

        // Money without tickets: a goodwill refund, or one made outside Evently. The buyer keeps the tickets until all of
        // the money is back.
        bool closes = request.IsFullyRefunded && current.Order.Status == OrderStatus.Paid;
        if (request.RefundAmount <= decimal.Zero && !closes)
        {
            return Result.Success();
        }

        IReadOnlyList<Ticket> tickets = closes ? current.ValidTickets : [];
        refundRepository.Insert(OrderRefund.AlreadyMade(
            request.RefundId == Guid.Empty ? Guid.CreateVersion7() : request.RefundId,
            current.Order,
            OriginOf(request, current.Order),
            current.SharesOf(tickets),
            request.RefundAmount,
            request.SellerMustPay,
            dateTimeProvider.UtcNow));

        if (tickets.Count > 0)
        {
            return await refunder.VoidAsync(current, tickets, cancellationToken);
        }

        return closes ? current.Order.Refund() : Result.Success();
    }

    private static OrderRefundOrigin OriginOf(ApplyPaymentRefundedCommand request, Order order) => request.Source switch
    {
        RefundSource.Gateway => OrderRefundOrigin.Gateway,
        RefundSource.Dispute => OrderRefundOrigin.Dispute,
        _ => order.Status is OrderStatus.Expired or OrderStatus.Canceled ? OrderRefundOrigin.LatePayment : OrderRefundOrigin.Organizer
    };
}
