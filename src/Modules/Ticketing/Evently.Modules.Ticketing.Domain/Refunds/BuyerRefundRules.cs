using Evently.Common.Domain;
using Evently.Common.Domain.Refunds;

namespace Evently.Modules.Ticketing.Domain.Refunds;

/// <summary>Everything about a ticket that decides whether its buyer gets the money back.</summary>
public sealed record BuyerRefundContext(
    decimal Amount,
    bool Used,
    bool Transferred,
    DateTime OrderedAtUtc,
    RefundPolicy Policy,
    DateTime EventStartsAtUtc,
    DateTime? EventEndsAtUtc,
    DateTime? RescheduledAtUtc,
    DateTime? RefundWindowUntilUtc);

public enum BuyerRefundDecision
{
    /// <summary>The buyer gets the money without anyone's approval.</summary>
    Automatic = 0,

    /// <summary>The organizer decides.</summary>
    OnRequest = 1,

    No = 2
}

/// <summary>
/// What a buyer may do on their own. It never limits the organizer, and cancelled events don't come here: they are
/// refunded without anyone asking.
/// </summary>
public static class BuyerRefundRules
{
    /// <summary>How long after the event a buyer may still ask (it did not happen as sold, they fell ill, ...).</summary>
    public static readonly TimeSpan RequestPeriodAfterEvent = TimeSpan.FromDays(14);

    /// <summary>Until when a ticket that comes back automatically now will keep doing so.</summary>
    public static DateTime AutomaticUntilUtc(BuyerRefundContext ticket, DateTime utcNow)
    {
        DateTime until = ticket.Amount == decimal.Zero ? ticket.EventStartsAtUtc : ticket.Policy.AutomaticUntilUtc(ticket.EventStartsAtUtc) ?? utcNow;

        return ticket.OrderedAtUtc < ticket.RescheduledAtUtc && ticket.RefundWindowUntilUtc > until ? ticket.RefundWindowUntilUtc.Value : until;
    }

    public static (BuyerRefundDecision Decision, Error? Why) Decide(BuyerRefundContext ticket, DateTime utcNow)
    {
        if (ticket.Used)
        {
            return (BuyerRefundDecision.No, OrderRefundErrors.TicketUsed);
        }

        if (ticket.Transferred)
        {
            return (BuyerRefundDecision.No, OrderRefundErrors.TicketTransferred);
        }

        bool started = utcNow >= ticket.EventStartsAtUtc;

        // Giving back a free place costs nobody anything and frees it for someone else.
        if (ticket.Amount == decimal.Zero)
        {
            return started ? (BuyerRefundDecision.No, OrderRefundErrors.TooLate) : (BuyerRefundDecision.Automatic, null);
        }

        // The date they bought is not the date they would get.
        if (ticket.OrderedAtUtc < ticket.RescheduledAtUtc && utcNow <= ticket.RefundWindowUntilUtc)
        {
            return (BuyerRefundDecision.Automatic, null);
        }

        if (ticket.Policy == RefundPolicy.None)
        {
            return (BuyerRefundDecision.No, OrderRefundErrors.NoRefunds);
        }

        if (!started && utcNow <= ticket.Policy.AutomaticUntilUtc(ticket.EventStartsAtUtc))
        {
            return (BuyerRefundDecision.Automatic, null);
        }

        return utcNow > (ticket.EventEndsAtUtc ?? ticket.EventStartsAtUtc) + RequestPeriodAfterEvent
            ? (BuyerRefundDecision.No, OrderRefundErrors.TooLate)
            : (BuyerRefundDecision.OnRequest, null);
    }
}
