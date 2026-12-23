namespace Evently.Modules.Ticketing.Domain.Revenue;

public enum RevenueEntryKind
{
    Sale = 0,
    Refund = 1
}

/// <summary>
/// One line of an organization's revenue ledger: per order item, what the buyer paid (gross),
/// Evently's fee and what the organizer keeps (net). Sales are positive, refunds negative.
/// Append-only; <see cref="SourceId"/> (order id for a sale, refund id for a refund) together with
/// the order item makes every line idempotent.
/// </summary>
public sealed class RevenueEntry
{
    private RevenueEntry()
    {
    }

    public Guid Id { get; private init; }

    public Guid OrganizationId { get; private init; }

    public Guid OrderId { get; private init; }

    public Guid OrderItemId { get; private init; }

    public Guid EventId { get; private init; }

    public Guid TicketTypeId { get; private init; }

    public RevenueEntryKind Kind { get; private init; }

    public Guid SourceId { get; private init; }

    /// <summary>Tickets sold (sale) or given back (refund: negative, 0 when the buyer keeps the tickets).</summary>
    public decimal Quantity { get; private init; }

    public decimal Gross { get; private init; }

    public decimal Fee { get; private init; }

    public decimal Net { get; private init; }

    public string Currency { get; private init; }

    public DateTime OccurredAtUtc { get; private init; }

    public static RevenueEntry Sale(Guid organizationId, Guid orderId, LedgerAmounts amounts, string currency, DateTime utcNow) => new()
    {
        Id = Guid.CreateVersion7(),
        OrganizationId = organizationId,
        OrderId = orderId,
        OrderItemId = amounts.Line.OrderItemId,
        EventId = amounts.Line.EventId,
        TicketTypeId = amounts.Line.TicketTypeId,
        Kind = RevenueEntryKind.Sale,
        SourceId = orderId,
        Quantity = amounts.Line.Quantity,
        Gross = amounts.Line.Gross,
        Fee = amounts.Fee,
        Net = amounts.Net,
        Currency = currency,
        OccurredAtUtc = utcNow
    };

    public static RevenueEntry Refund(RevenueEntry sale, Guid refundId, decimal gross, decimal fee, decimal returnedTickets, DateTime utcNow) => new()
    {
        Id = Guid.CreateVersion7(),
        OrganizationId = sale.OrganizationId,
        OrderId = sale.OrderId,
        OrderItemId = sale.OrderItemId,
        EventId = sale.EventId,
        TicketTypeId = sale.TicketTypeId,
        Kind = RevenueEntryKind.Refund,
        SourceId = refundId,
        Quantity = -returnedTickets,
        Gross = gross,
        Fee = fee,
        Net = gross - fee,
        Currency = sale.Currency,
        OccurredAtUtc = utcNow
    };
}

public interface IRevenueLedgerRepository
{
    /// <summary>Serializes ledger writes of one organization (the free threshold is a running total). Needs an open transaction.</summary>
    Task LockOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);

    Task<bool> HasSourceAsync(Guid sourceId, CancellationToken cancellationToken = default);

    /// <summary>Gross (sales minus refunds) of the organization in <paramref name="year"/>, in <paramref name="currency"/>.</summary>
    Task<decimal> GetYearGrossAsync(Guid organizationId, string currency, int year, CancellationToken cancellationToken = default);

    /// <summary>The sale and every refund booked for an order.</summary>
    Task<IReadOnlyList<RevenueEntry>> GetEntriesAsync(Guid orderId, CancellationToken cancellationToken = default);

    void InsertRange(IEnumerable<RevenueEntry> entries);
}
