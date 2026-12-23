using System.Data.Common;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Payments.SyncReplicas;
using Evently.Modules.Ticketing.Application.Revenue.RecordSale;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Revenue;
using MediatR;

namespace Evently.Modules.Ticketing.Application.Revenue.RecordRefund;

internal sealed class RecordRefundCommandHandler(
    IOrderPaymentReplicaStore paymentReplicaStore,
    IOrderRepository orderRepository,
    IOrderRefundRepository refundRepository,
    IRevenueLedgerRepository ledger,
    ISellerFeeAccountRepository feeAccountRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork,
    ISender sender)
    : ICommandHandler<RecordRefundCommand>
{
    public async Task<Result> Handle(RecordRefundCommand request, CancellationToken cancellationToken)
    {
        OrderPaymentReplica? payment = request.PaymentId is { } paymentId ? await paymentReplicaStore.GetAsync(paymentId, cancellationToken) : null;
        if ((payment?.OrderId ?? request.OrderId) is not { } orderId)
        {
            return Result.Failure(PaymentErrors.NotFound(request.PaymentId ?? Guid.Empty));
        }

        Order? order = await orderRepository.GetAsync(orderId, cancellationToken);
        if (order is not { Status: OrderStatus.Paid or OrderStatus.Refunded })
        {
            // The money came after the order had closed: it was never a sale.
            return Result.Success();
        }

        // A very quick refund can overtake the message that books the sale.
        Result saleBooked = await sender.Send(new RecordSaleCommand(order.Id), cancellationToken);
        if (saleBooked.IsFailure)
        {
            return saleBooked;
        }

        await using DbTransaction transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await ledger.LockOrganizationAsync(order.OrganizationId, cancellationToken);

        if (await ledger.HasSourceAsync(request.RefundId, cancellationToken))
        {
            return Result.Success();
        }

        IReadOnlyList<RevenueEntry> entries = await ledger.GetEntriesAsync(order.Id, cancellationToken);
        List<RevenueEntry> sale = [.. entries.Where(e => e.Kind == RevenueEntryKind.Sale)];
        if (sale.Count == 0)
        {
            return Result.Success();
        }

        OrderRefund? refund = await refundRepository.GetAsync(request.RefundId, cancellationToken);
        ILookup<Guid, OrderRefundTicket> returned = (refund?.Tickets ?? []).Where(t => t.Returned).ToLookup(t => t.OrderItemId);
        ILookup<Guid, RevenueEntry> booked = entries.ToLookup(e => e.OrderItemId);

        // Refunded before any ticket was issued: all of them are off the count.
        bool neverIssued = order is { Status: OrderStatus.Refunded, TicketsIssued: false };

        // Gateways keep the split-off fee when the refund did not come from Evently, so Evently still holds it.
        bool returnsFee = request.Source == RefundSource.Evently || payment?.PlatformFeeCollected is null;
        IReadOnlyList<RefundedLine> lines = PlatformFeeCalculator.ForRefund(
            [.. sale.Select(s => new RefundableLine(
                s.OrderItemId,
                s.Gross,
                s.Fee,
                booked[s.OrderItemId].Sum(e => e.Gross),
                booked[s.OrderItemId].Sum(e => e.Fee),
                returned[s.OrderItemId].Sum(t => t.Amount)))],
            request.Amount,
            order.Currency,
            returnsFee);

        // Free tickets move no money, but they are off the count too.
        DateTime utcNow = dateTimeProvider.UtcNow;
        foreach (RevenueEntry sold in sale)
        {
            RefundedLine? line = lines.FirstOrDefault(l => l.OrderItemId == sold.OrderItemId);
            decimal tickets = neverIssued ? sold.Quantity : returned[sold.OrderItemId].Count();
            if (line is not null || tickets > decimal.Zero)
            {
                ledger.InsertRange([RevenueEntry.Refund(sold, request.RefundId, line?.Gross ?? decimal.Zero, line?.Fee ?? decimal.Zero, tickets, utcNow)]);
            }
        }

        decimal totalFeeRefunded = -lines.Sum(r => r.Fee);
        // Fees split off at the gateway come back with the gateway refund (Stripe refund_application_fee).
        if (totalFeeRefunded > decimal.Zero && payment is { PaymentConnectionId: not null, PlatformFeeCollected: null })
        {
            SellerFeeAccount? account = await feeAccountRepository.GetAsync(order.OrganizationId, order.Currency, cancellationToken);
            account?.RecordFeeRefunded(totalFeeRefunded, utcNow);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }
}
