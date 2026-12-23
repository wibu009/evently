using Evently.Common.Domain;
using Evently.Modules.Ticketing.Domain.Orders;

namespace Evently.Modules.Ticketing.Domain.Refunds;

public enum OrderRefundOrigin
{
    Buyer = 0,
    Organizer = 1,
    EventCanceled = 2,
    EventTakenDown = 3,

    /// <summary>The payment arrived after the order had closed.</summary>
    LatePayment = 4,

    /// <summary>Made by the seller in the payment gateway's own dashboard.</summary>
    Gateway = 5,

    /// <summary>The buyer's bank took the money back.</summary>
    Dispute = 6
}

public enum OrderRefundStatus
{
    /// <summary>Waits for the organizer's answer; the tickets still work.</summary>
    Requested = 0,

    Declined = 1,

    /// <summary>The tickets are void and the money is being sent.</summary>
    Processing = 2,

    /// <summary>The gateway could not send the money: the seller pays the buyer directly.</summary>
    SellerMustPay = 3,

    Completed = 4,

    /// <summary>A request that another refund of the same tickets answered (for example a canceled event).</summary>
    Superseded = 5
}

/// <summary>What one ticket is worth in its order: its exact share of what was paid.</summary>
public sealed record TicketShare(Guid TicketId, Guid OrderItemId, Guid TicketTypeId, decimal Amount);

public sealed class OrderRefundTicket
{
    private OrderRefundTicket()
    {
    }

    public Guid RefundId { get; private init; }

    public Guid TicketId { get; private init; }

    public Guid OrderItemId { get; private init; }

    public Guid TicketTypeId { get; private init; }

    public decimal Amount { get; private init; }

    /// <summary>The ticket was given back by this refund. A ticket is given back at most once (unique in the database).</summary>
    public bool Returned { get; internal set; }

    internal static OrderRefundTicket Create(Guid refundId, TicketShare share, bool returned) => new()
    {
        RefundId = refundId,
        TicketId = share.TicketId,
        OrderItemId = share.OrderItemId,
        TicketTypeId = share.TicketTypeId,
        Amount = share.Amount,
        Returned = returned
    };
}

/// <summary>
/// Money going back for an order: who wanted it, which tickets were given back for it and where it stands. The id is the
/// refund's id in Payments too, so both sides talk about the same refund however often a message is repeated.
/// </summary>
public sealed class OrderRefund : Entity
{
    public const int MaxTextLength = 500;

    /// <summary>After this many refusals a buyer writes to the organizer instead of asking again.</summary>
    public const int MaxDeclinedRequests = 3;

    private readonly List<OrderRefundTicket> _tickets = [];

    private OrderRefund()
    {
    }

    public Guid Id { get; private init; }

    public Guid OrderId { get; private init; }

    public Guid OrganizationId { get; private init; }

    public Guid CustomerId { get; private init; }

    public OrderRefundOrigin Origin { get; private init; }

    public OrderRefundStatus Status { get; private set; }

    public decimal Amount { get; private set; }

    public string Currency { get; private init; }

    public string? Reason { get; private init; }

    public DateTime CreatedAtUtc { get; private init; }

    /// <summary>The organizer's team member who refunded or answered; null when the rules decided.</summary>
    public Guid? DecidedBy { get; private set; }

    public DateTime? DecidedAtUtc { get; private set; }

    public string? DecisionNote { get; private set; }

    /// <summary>When Payments took the refund over; until then the request is repeated.</summary>
    public DateTime? HandedOverAtUtc { get; private set; }

    public DateTime? CompletedAtUtc { get; private set; }

    public IReadOnlyCollection<OrderRefundTicket> Tickets => [.. _tickets];

    /// <summary>A buyer asks for money the event's policy does not promise: the organizer decides.</summary>
    /// <param name="amount">What the tickets cost, or less when part of the order was already refunded.</param>
    public static OrderRefund Request(Order order, IReadOnlyCollection<TicketShare> tickets, decimal amount, string? reason, DateTime utcNow)
    {
        OrderRefund refund = New(Guid.CreateVersion7(), order, OrderRefundOrigin.Buyer, amount, reason, utcNow);
        refund.Status = OrderRefundStatus.Requested;
        refund._tickets.AddRange(tickets.Select(t => OrderRefundTicket.Create(refund.Id, t, returned: false)));
        refund.RaiseDomainEvent(new OrderRefundRequestedDomainEvent(refund.Id));

        return refund;
    }

    /// <summary>The tickets are given back now and <paramref name="amount"/> goes out through Payments.</summary>
    public static OrderRefund Start(
        Order order,
        OrderRefundOrigin origin,
        IReadOnlyCollection<TicketShare> tickets,
        decimal amount,
        Guid? decidedBy,
        string? reason,
        DateTime utcNow)
    {
        OrderRefund refund = New(Guid.CreateVersion7(), order, origin, amount, reason, utcNow);
        refund.GiveBack(tickets, amount, decidedBy, null, utcNow);

        return refund;
    }

    /// <summary>Money Payments already returned without Ticketing having asked for it.</summary>
    public static OrderRefund AlreadyMade(
        Guid id,
        Order order,
        OrderRefundOrigin origin,
        IReadOnlyCollection<TicketShare> tickets,
        decimal amount,
        bool sellerMustPay,
        DateTime utcNow)
    {
        OrderRefund refund = New(id, order, origin, amount, null, utcNow);
        refund.HandedOverAtUtc = utcNow;
        refund.GiveBack(tickets, amount, null, null, utcNow);
        refund.ApplyPayment(amount, sellerMustPay, utcNow);

        return refund;
    }

    public Result Approve(IReadOnlyCollection<TicketShare> tickets, decimal amount, Guid decidedBy, string? note, DateTime utcNow)
    {
        if (Status != OrderRefundStatus.Requested)
        {
            return Result.Failure(OrderRefundErrors.AlreadyAnswered);
        }

        GiveBack(tickets, amount, decidedBy, note, utcNow);

        return Result.Success();
    }

    public Result Decline(Guid decidedBy, string? note, DateTime utcNow)
    {
        if (Status != OrderRefundStatus.Requested)
        {
            return Result.Failure(OrderRefundErrors.AlreadyAnswered);
        }

        Status = OrderRefundStatus.Declined;
        Decide(decidedBy, note, utcNow);
        CompletedAtUtc = utcNow;
        RaiseDomainEvent(new OrderRefundDeclinedDomainEvent(Id));

        return Result.Success();
    }

    public void Supersede(DateTime utcNow)
    {
        if (Status == OrderRefundStatus.Requested)
        {
            Status = OrderRefundStatus.Superseded;
            CompletedAtUtc = utcNow;
        }
    }

    public void MarkHandedOver(DateTime utcNow) => HandedOverAtUtc ??= utcNow;

    /// <summary>Payments reports the refund as booked. The amount can only be lower: part of it may have been returned before.</summary>
    public void ApplyPayment(decimal amount, bool sellerMustPay, DateTime utcNow)
    {
        if (Status != OrderRefundStatus.Processing)
        {
            return;
        }

        HandedOverAtUtc ??= utcNow;
        Amount = decimal.Min(Amount, amount);
        MoveMoney(sellerMustPay, bySeller: false, utcNow);
    }

    /// <summary>The money of a booked refund moved on: it came back to the seller, or the seller paid it.</summary>
    public void UpdateMoney(bool sellerMustPay, bool paidBySeller, DateTime utcNow)
    {
        if (Status is OrderRefundStatus.Processing or OrderRefundStatus.SellerMustPay or OrderRefundStatus.Completed)
        {
            MoveMoney(sellerMustPay, paidBySeller, utcNow);
        }
    }

    private void MoveMoney(bool sellerMustPay, bool bySeller, DateTime utcNow)
    {
        OrderRefundStatus next = sellerMustPay ? OrderRefundStatus.SellerMustPay : OrderRefundStatus.Completed;
        if (next == Status)
        {
            return;
        }

        Status = next;
        CompletedAtUtc = sellerMustPay ? null : utcNow;

        // When the seller pays (or has to), Payments writes to both sides itself.
        if (!sellerMustPay && !bySeller)
        {
            RaiseDomainEvent(new OrderRefundCompletedDomainEvent(Id));
        }
    }

    private void GiveBack(IReadOnlyCollection<TicketShare> tickets, decimal amount, Guid? decidedBy, string? note, DateTime utcNow)
    {
        HashSet<Guid> returned = [.. tickets.Select(t => t.TicketId)];
        _tickets.RemoveAll(t => !returned.Contains(t.TicketId));
        foreach (OrderRefundTicket ticket in _tickets)
        {
            ticket.Returned = true;
        }

        _tickets.AddRange(tickets
            .Where(t => _tickets.TrueForAll(known => known.TicketId != t.TicketId))
            .Select(t => OrderRefundTicket.Create(Id, t, returned: true))
            .ToList());

        Amount = amount;
        Status = OrderRefundStatus.Processing;
        Decide(decidedBy, note, utcNow);
        RaiseDomainEvent(new OrderRefundStartedDomainEvent(Id));

        // Free tickets, or money that was returned before: nothing left to send.
        if (amount == decimal.Zero)
        {
            MoveMoney(sellerMustPay: false, bySeller: false, utcNow);
        }
    }

    private void Decide(Guid? decidedBy, string? note, DateTime utcNow)
    {
        DecidedBy = decidedBy;
        DecidedAtUtc = utcNow;
        DecisionNote = Clean(note);
    }

    private static OrderRefund New(Guid id, Order order, OrderRefundOrigin origin, decimal amount, string? reason, DateTime utcNow) => new()
    {
        Id = id,
        OrderId = order.Id,
        OrganizationId = order.OrganizationId,
        CustomerId = order.CustomerId,
        Origin = origin,
        Status = OrderRefundStatus.Processing,
        Amount = amount,
        Currency = order.Currency,
        Reason = Clean(reason),
        CreatedAtUtc = utcNow
    };

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}

public sealed class OrderRefundRequestedDomainEvent(Guid refundId) : DomainEvent
{
    public Guid RefundId { get; init; } = refundId;
}

public sealed class OrderRefundDeclinedDomainEvent(Guid refundId) : DomainEvent
{
    public Guid RefundId { get; init; } = refundId;
}

/// <summary>Tickets were given back. The money may still be on its way.</summary>
public sealed class OrderRefundStartedDomainEvent(Guid refundId) : DomainEvent
{
    public Guid RefundId { get; init; } = refundId;
}

/// <summary>The gateway took the refund (or there was nothing to pay back).</summary>
public sealed class OrderRefundCompletedDomainEvent(Guid refundId) : DomainEvent
{
    public Guid RefundId { get; init; } = refundId;
}

public static class OrderRefundErrors
{
    public static readonly Error NotFound = Error.NotFound("OrderRefunds.NotFound", "Refund not found");

    public static readonly Error AlreadyAnswered = Error.Conflict("OrderRefunds.AlreadyAnswered", "This refund request was already answered");

    public static readonly Error RequestPending = Error.Conflict(
        "OrderRefunds.RequestPending",
        "You already asked for a refund of this order. The organizer hasn't answered yet.");

    public static readonly Error DeclinedTooOften = Error.Conflict(
        "OrderRefunds.DeclinedTooOften",
        "The organizer declined your requests for this order. Contact them directly.");

    public static readonly Error NothingToRefund = Error.Conflict("OrderRefunds.NothingToRefund", "These tickets were already given back");

    public static readonly Error TicketsNotReady = Error.Conflict(
        "OrderRefunds.TicketsNotReady",
        "The tickets of this order are still being issued. Try again in a moment.");

    public static readonly Error DisputeOpen = Error.Conflict(
        "OrderRefunds.DisputeOpen",
        "The buyer's bank is deciding on a dispute about this payment. Refunds are on hold until then.");

    public static readonly Error TicketUsed = Error.Problem("OrderRefunds.TicketUsed", "A ticket that was used at the door can only be refunded by the organizer");

    public static readonly Error TicketTransferred = Error.Problem(
        "OrderRefunds.TicketTransferred",
        "A ticket you gave to someone else can only be refunded by the organizer");

    public static readonly Error NoRefunds = Error.Problem("OrderRefunds.NoRefunds", "The organizer doesn't offer refunds for this event");

    public static readonly Error TooLate = Error.Problem("OrderRefunds.TooLate", "It's too late to ask for a refund of this event");
}

public interface IOrderRefundRepository
{
    Task<OrderRefund?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrderRefund>> GetForOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    void Insert(OrderRefund refund);
}
