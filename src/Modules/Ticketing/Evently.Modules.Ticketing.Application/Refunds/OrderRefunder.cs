using System.Data.Common;
using Evently.Common.Application.Clock;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Tickets;
using Microsoft.Extensions.Logging;

namespace Evently.Modules.Ticketing.Application.Refunds;

/// <summary>An order with everything a refund has to know, read while its row is locked.</summary>
public sealed record RefundableOrder(
    Order Order,
    IReadOnlyList<Ticket> Tickets,
    IReadOnlyList<OrderRefund> Refunds,
    OrderPaymentReplica? Payment)
{
    public IReadOnlyList<Ticket> ValidTickets { get; } = [.. Tickets.Where(t => !t.Archived)];

    public OrderRefund? OpenRequest { get; } = Refunds.FirstOrDefault(r => r.Status == OrderRefundStatus.Requested);

    /// <summary>The payment is known to have arrived, so there is something to give back (or it was free).</summary>
    public bool IsSettled => Order.NetPrice == decimal.Zero || Payment?.Status == PaymentStatus.Succeeded;

    /// <summary>
    /// What was paid and not promised back yet. Payments keeps the authoritative figure and never returns more than that;
    /// this one also counts refunds still on their way there.
    /// </summary>
    public decimal Refundable
    {
        get
        {
            decimal promised = Refunds
                .Where(r => r.Status is OrderRefundStatus.Processing or OrderRefundStatus.SellerMustPay or OrderRefundStatus.Completed)
                .Sum(r => r.Amount);

            return Payment is null ? decimal.Zero : decimal.Max(decimal.Zero, Payment.Amount - decimal.Max(promised, Payment.AmountRefunded ?? decimal.Zero));
        }
    }

    /// <summary>How many tickets of an order line were given back one by one.</summary>
    public int ReturnedOf(Guid orderItemId) => Refunds.SelectMany(r => r.Tickets).Count(t => t.Returned && t.OrderItemId == orderItemId);

    public IReadOnlyList<TicketShare> SharesOf(IReadOnlyCollection<Ticket> tickets)
    {
        HashSet<Guid> wanted = [.. tickets.Select(t => t.Id)];

        return [.. Order.SharesOf(Tickets).Where(s => wanted.Contains(s.TicketId))];
    }
}

/// <summary>
/// The one place where tickets are taken back: voids them, frees the places, closes the order when nothing is left of it and
/// has Payments return the money. Every kind of refund goes through here, so they all follow the same steps.
/// </summary>
public sealed class OrderRefunder(
    IOrderRepository orderRepository,
    ITicketRepository ticketRepository,
    ITicketTypeRepository ticketTypeRepository,
    IEventRepository eventRepository,
    ITicketTransferRepository transferRepository,
    IOrderRefundRepository refundRepository,
    IOrderPaymentReplicaStore paymentReplicaStore,
    IPaymentsServiceClient paymentsServiceClient,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork,
    ILogger<OrderRefunder> logger)
{
    /// <summary>Locks the order until the caller's transaction ends: two refunds of one order never overlap.</summary>
    public async Task<RefundableOrder?> LockAsync(Guid orderId, CancellationToken cancellationToken)
    {
        Order? order = await orderRepository.GetWithLockAsync(orderId, cancellationToken);
        if (order is null)
        {
            return null;
        }

        return new RefundableOrder(
            order,
            [.. await ticketRepository.GetForOrderAsync(orderId, cancellationToken)],
            await refundRepository.GetForOrderAsync(orderId, cancellationToken),
            await paymentReplicaStore.GetForOrderAsync(orderId, cancellationToken));
    }

    /// <summary>Takes <paramref name="tickets"/> back and books their refund. The caller saves and commits.</summary>
    /// <param name="request">The buyer's request this answers, if there is one.</param>
    public async Task<Result<OrderRefund>> GiveBackAsync(
        RefundableOrder current,
        IReadOnlyCollection<Ticket> tickets,
        OrderRefundOrigin origin,
        Guid? decidedBy,
        string? note,
        OrderRefund? request,
        CancellationToken cancellationToken)
    {
        DateTime utcNow = dateTimeProvider.UtcNow;
        IReadOnlyList<TicketShare> shares = current.SharesOf(tickets);
        decimal amount = decimal.Min(shares.Sum(s => s.Amount), current.Refundable);

        OrderRefund refund;
        if (request is null)
        {
            refund = OrderRefund.Start(current.Order, origin, shares, amount, decidedBy, note, utcNow);
            refundRepository.Insert(refund);
        }
        else
        {
            Result approved = request.Approve(shares, amount, decidedBy ?? Guid.Empty, note, utcNow);
            if (approved.IsFailure)
            {
                return Result.Failure<OrderRefund>(approved.Error);
            }

            refund = request;
        }

        Result voided = await VoidAsync(current, tickets, cancellationToken);

        return voided.IsFailure ? Result.Failure<OrderRefund>(voided.Error) : refund;
    }

    /// <summary>Refunds an order whose tickets were never issued, so there are none to take back.</summary>
    public OrderRefund GiveBackUnissued(RefundableOrder current, OrderRefundOrigin origin, string? note)
    {
        var refund = OrderRefund.Start(current.Order, origin, [], current.Refundable, null, note, dateTimeProvider.UtcNow);
        refundRepository.Insert(refund);
        _ = current.Order.Refund();

        return refund;
    }

    /// <summary>Voids tickets whose refund is already booked.</summary>
    public async Task<Result> VoidAsync(RefundableOrder current, IReadOnlyCollection<Ticket> tickets, CancellationToken cancellationToken)
    {
        DateTime utcNow = dateTimeProvider.UtcNow;
        foreach (Ticket ticket in tickets)
        {
            ticket.Archive();
            if (await transferRepository.GetPendingAsync(ticket.Id, cancellationToken) is { } offer && offer.Cancel(utcNow).IsFailure)
            {
                offer.Expire(utcNow);
            }
        }

        // Always in the same order, so that two refunds never wait for each other.
        foreach (IGrouping<Guid, Ticket> group in tickets.GroupBy(t => t.TicketTypeId).OrderBy(g => g.Key))
        {
            Result restocked = await RestockAsync(group.Key, group.Count(), cancellationToken);
            if (restocked.IsFailure)
            {
                return restocked;
            }
        }

        if (current.OpenRequest is { } open && open.Tickets.All(t => current.Tickets.Any(ticket => ticket.Id == t.TicketId && ticket.Archived)))
        {
            open.Supersede(utcNow);
        }

        if (current.Order.Status == OrderStatus.Paid && current.Tickets.All(t => t.Archived))
        {
            _ = current.Order.Refund();
        }

        return Result.Success();
    }

    /// <summary>Puts places back on sale while the event still sells any. Needs an open transaction.</summary>
    public async Task<Result> RestockAsync(Guid ticketTypeId, decimal quantity, CancellationToken cancellationToken)
    {
        TicketType? ticketType;
        try
        {
            ticketType = await ticketTypeRepository.GetWithLockAsync(ticketTypeId, cancellationToken);
        }
        catch (TicketTypeBusyException)
        {
            return Result.Failure(OrderErrors.InventoryBusy);
        }

        if (ticketType is null)
        {
            logger.LogWarning("The ticket type {TicketTypeId} no longer exists and cannot be restocked", ticketTypeId);

            return Result.Success();
        }

        Event? @event = await eventRepository.GetAsync(ticketType.EventId, cancellationToken);

        return @event?.CanResell(dateTimeProvider.UtcNow) == true ? ticketType.Restock(quantity) : Result.Success();
    }

    /// <summary>
    /// Asks Payments for the money right after the commit. If that fails nothing is lost: the refund's domain event repeats
    /// it from the outbox until Payments took it.
    /// </summary>
    public async Task<Result> HandOverAsync(OrderRefund refund, CancellationToken cancellationToken)
    {
        if (refund.Status != OrderRefundStatus.Processing || refund.HandedOverAtUtc is not null)
        {
            return Result.Success();
        }

        Result sent = await paymentsServiceClient.RefundOrderPaymentAsync(
            refund.OrderId,
            refund.Reason ?? refund.DecisionNote,
            refund.Id,
            refund.Amount,
            cancellationToken);
        if (sent.IsFailure)
        {
            logger.LogWarning("Refund {RefundId} could not be handed to Payments yet: {Error}", refund.Id, sent.Error.Code);

            return sent;
        }

        refund.MarkHandedOver(dateTimeProvider.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task CommitAsync(DbTransaction transaction, CancellationToken cancellationToken)
    {
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
