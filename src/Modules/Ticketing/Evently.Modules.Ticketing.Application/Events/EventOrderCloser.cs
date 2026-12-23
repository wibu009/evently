using System.Data.Common;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Orders.ReleaseOrder;
using Evently.Modules.Ticketing.Application.Refunds;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Tickets;
using MediatR;

namespace Evently.Modules.Ticketing.Application.Events;

/// <summary>
/// Winds up the orders of an event that will not happen: open checkouts are released and every buyer gets the money for this
/// event's tickets back without asking. Safe to repeat: tickets already taken back are not looked at again.
/// </summary>
public sealed class EventOrderCloser(
    IOrderRepository orderRepository,
    IEventRepository eventRepository,
    ITicketTypeRepository ticketTypeRepository,
    OrderRefunder refunder,
    IUnitOfWork unitOfWork,
    ISender sender)
{
    /// <summary>Does as many orders as possible and returns the first failure, so that the caller is retried for the rest.</summary>
    public async Task<Result> CloseAllAsync(Event @event, CancellationToken cancellationToken)
    {
        var outcome = Result.Success();
        foreach (Order pending in await orderRepository.GetPendingForEventAsync(@event.Id, cancellationToken))
        {
            Result<ReleaseOutcome> released = await sender.Send(
                new ReleaseOrderCommand(pending.Id, ReleaseKind.Cancel, ReasonOf(@event)),
                cancellationToken);
            outcome = outcome.IsFailure ? outcome : released;
        }

        foreach (Order paid in await orderRepository.GetPaidForEventAsync(@event.Id, cancellationToken))
        {
            Result refunded = await RefundAsync(paid.Id, cancellationToken);
            outcome = outcome.IsFailure ? outcome : refunded;
        }

        return outcome;
    }

    /// <summary>Takes back the tickets of one order whose events were canceled or removed.</summary>
    public async Task<Result> RefundAsync(Guid orderId, CancellationToken cancellationToken)
    {
        List<OrderRefund> started = [];
        await using (DbTransaction transaction = await unitOfWork.BeginTransactionAsync(cancellationToken))
        {
            RefundableOrder? current = await refunder.LockAsync(orderId, cancellationToken);
            if (current is not { Order.Status: OrderStatus.Paid })
            {
                return Result.Success();
            }

            // The money arrived but its record is still on the way: refunding now would return nothing.
            if (!current.IsSettled)
            {
                return Result.Failure(OrderRefundErrors.TicketsNotReady);
            }

            if (current.Order.TicketsIssued)
            {
                foreach (IGrouping<Guid, Ticket> group in current.ValidTickets.GroupBy(t => t.EventId).ToList())
                {
                    if (await eventRepository.GetAsync(group.Key, cancellationToken) is not { WillNotHappen: true } closed)
                    {
                        continue;
                    }

                    Result<OrderRefund> refund = await refunder.GiveBackAsync(
                        current with { Refunds = [.. current.Refunds, .. started] },
                        [.. group],
                        OriginOf(closed),
                        null,
                        ReasonOf(closed),
                        null,
                        cancellationToken);
                    if (refund.IsFailure)
                    {
                        return refund;
                    }

                    started.Add(refund.Value);
                }
            }
            else if (await OnlyClosedEventAsync(current.Order, cancellationToken) is { } onlyEvent)
            {
                started.Add(refunder.GiveBackUnissued(current, OriginOf(onlyEvent), ReasonOf(onlyEvent)));
            }

            // Otherwise the order also holds tickets of events that do take place: once its tickets are issued, those of the
            // closed event are taken back (RefundClosedEventsOnTicketsIssuedDomainEventHandler).
            await refunder.CommitAsync(transaction, cancellationToken);
        }

        foreach (OrderRefund refund in started)
        {
            _ = await refunder.HandOverAsync(refund, cancellationToken);
        }

        return Result.Success();
    }

    private async Task<Event?> OnlyClosedEventAsync(Order order, CancellationToken cancellationToken)
    {
        Event? closed = null;
        foreach (OrderItem item in order.OrderItems)
        {
            TicketType? ticketType = await ticketTypeRepository.GetAsync(item.TicketTypeId, cancellationToken);
            if (ticketType is null || await eventRepository.GetAsync(ticketType.EventId, cancellationToken) is not { WillNotHappen: true } @event)
            {
                return null;
            }

            closed = @event;
        }

        return closed;
    }

    private static OrderRefundOrigin OriginOf(Event @event) => @event.TakenDown ? OrderRefundOrigin.EventTakenDown : OrderRefundOrigin.EventCanceled;

    private static string ReasonOf(Event @event) => @event.TakenDown ? "The event was removed from Evently." : "The event was canceled.";
}
