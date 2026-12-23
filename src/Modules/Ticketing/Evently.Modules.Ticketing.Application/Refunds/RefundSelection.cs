using Evently.Common.Domain;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Tickets;

namespace Evently.Modules.Ticketing.Application.Refunds;

/// <summary>The tickets a buyer or an organizer picked for a refund.</summary>
internal static class RefundSelection
{
    private const int MaxTickets = 200;

    internal const string Message = "Choose the tickets to refund, each of them once";

    internal static bool IsValid(IReadOnlyCollection<Guid>? ticketIds) =>
        ticketIds is { Count: > 0 and <= MaxTickets } && ticketIds.Distinct().Count() == ticketIds.Count;

    /// <summary>The valid tickets named by <paramref name="ticketIds"/>, or all that are left when it is null.</summary>
    internal static Result<IReadOnlyList<Ticket>> Pick(RefundableOrder current, IReadOnlyCollection<Guid>? ticketIds)
    {
        if (current.Order.Status != OrderStatus.Paid)
        {
            return Result.Failure<IReadOnlyList<Ticket>>(
                current.Order.Status == OrderStatus.Refunded ? OrderErrors.AlreadyRefunded : OrderErrors.NotPaid);
        }

        if (!current.Order.TicketsIssued || !current.IsSettled)
        {
            return Result.Failure<IReadOnlyList<Ticket>>(OrderRefundErrors.TicketsNotReady);
        }

        if (current.Payment is { DisputeOpen: true })
        {
            return Result.Failure<IReadOnlyList<Ticket>>(OrderRefundErrors.DisputeOpen);
        }

        IReadOnlyList<Ticket> tickets = ticketIds is null
            ? current.ValidTickets
            : [.. current.ValidTickets.Where(t => ticketIds.Contains(t.Id))];

        return tickets.Count == 0 || (ticketIds is not null && tickets.Count != ticketIds.Count)
            ? Result.Failure<IReadOnlyList<Ticket>>(OrderRefundErrors.NothingToRefund)
            : Result.Success(tickets);
    }
}
