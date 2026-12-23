using System.Data.Common;
using Dapper;
using Evently.Common.Domain;
using Evently.Common.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Refunds;

namespace Evently.Modules.Ticketing.Application.Refunds;

/// <param name="Status">An <see cref="OrderRefundStatus"/>.</param>
/// <param name="Origin">An <see cref="OrderRefundOrigin"/>.</param>
/// <param name="Note">The organizer's answer.</param>
public sealed record RefundHistoryItem(
    Guid Id,
    string Origin,
    string Status,
    decimal Amount,
    string Currency,
    int Tickets,
    string? Reason,
    string? Note,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc);

/// <summary>One ticket of an order with what decides about its refund.</summary>
internal sealed class RefundTicketRow
{
    public Guid Id { get; init; }

    public Guid TicketTypeId { get; init; }

    public string TicketTypeName { get; init; } = string.Empty;

    public Guid EventId { get; init; }

    public string EventTitle { get; init; } = string.Empty;

    public bool Archived { get; init; }

    public DateTime? UsedAtUtc { get; init; }

    public bool Transferred { get; init; }

    public int RefundPolicy { get; init; }

    public DateTime StartAtUtc { get; init; }

    public DateTime? EndAtUtc { get; init; }

    public DateTime? RescheduledAtUtc { get; init; }

    public DateTime? RefundWindowUntilUtc { get; init; }

    internal BuyerRefundContext ContextFor(decimal amount, DateTime orderedAtUtc) => new(
        amount,
        UsedAtUtc is not null,
        Transferred,
        orderedAtUtc,
        (RefundPolicy)RefundPolicy,
        StartAtUtc,
        EndAtUtc,
        RescheduledAtUtc,
        RefundWindowUntilUtc);
}

internal sealed class RefundOrderRow
{
    public Guid Id { get; init; }

    public Guid CustomerId { get; init; }

    public Guid OrganizationId { get; init; }

    public int Status { get; init; }

    public bool TicketsIssued { get; init; }

    public decimal NetPrice { get; init; }

    public string Currency { get; init; } = string.Empty;

    public DateTime CreatedAtUtc { get; init; }

    public Guid? PaymentId { get; init; }

    public decimal Refundable { get; init; }

    public bool DisputeOpen { get; init; }

    public string? SellerName { get; init; }

    public string? SellerEmail { get; init; }
}

internal static class RefundQueries
{
    internal static async Task<RefundOrderRow?> GetOrderAsync(DbConnection connection, Guid orderId, CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT o.id AS Id, o.customer_id AS CustomerId, o.organization_id AS OrganizationId, o.status AS Status,
                   o.tickets_issued AS TicketsIssued, GREATEST(o.total_price - o.discount_amount, 0) AS NetPrice,
                   o.currency AS Currency, o.created_at_utc AS CreatedAtUtc, p.id AS PaymentId,
                   CASE WHEN p.status = 1 THEN GREATEST(p.amount - GREATEST(COALESCE(p.amount_refunded, 0), COALESCE((
                       SELECT SUM(r.amount) FROM ticketing.order_refunds r WHERE r.order_id = o.id AND r.status IN (2, 3, 4)), 0)), 0) ELSE 0 END AS Refundable,
                   COALESCE(p.dispute_open, FALSE) AS DisputeOpen,
                   s.legal_name AS SellerName, s.billing_email AS SellerEmail
            FROM ticketing.orders o
            LEFT JOIN LATERAL (
                SELECT * FROM ticketing.payments pp WHERE pp.order_id = o.id ORDER BY pp.created_at_utc LIMIT 1) p ON TRUE
            LEFT JOIN ticketing.sellers s ON s.organization_id = o.organization_id
            WHERE o.id = @OrderId
            """;

        return await connection.QuerySingleOrDefaultAsync<RefundOrderRow>(
            new CommandDefinition(sql, new { OrderId = orderId }, cancellationToken: cancellationToken));
    }

    internal static async Task<List<RefundTicketRow>> GetTicketsAsync(DbConnection connection, Guid orderId, CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT t.id AS Id, t.ticket_type_id AS TicketTypeId, tt.name AS TicketTypeName, t.event_id AS EventId, e.title AS EventTitle,
                   t.archived AS Archived, t.used_at_utc AS UsedAtUtc, t.customer_id <> o.customer_id AS Transferred,
                   e.refund_policy AS RefundPolicy, e.start_at_utc AS StartAtUtc, e.end_at_utc AS EndAtUtc,
                   e.rescheduled_at_utc AS RescheduledAtUtc, e.refund_window_until_utc AS RefundWindowUntilUtc
            FROM ticketing.tickets t
            JOIN ticketing.orders o ON o.id = t.order_id
            JOIN ticketing.ticket_types tt ON tt.id = t.ticket_type_id
            JOIN ticketing.events e ON e.id = t.event_id
            WHERE t.order_id = @OrderId
            ORDER BY t.id
            """;

        return (await connection.QueryAsync<RefundTicketRow>(
            new CommandDefinition(sql, new { OrderId = orderId }, cancellationToken: cancellationToken))).AsList();
    }

    internal static async Task<Dictionary<Guid, decimal>> GetSharesAsync(
        DbConnection connection,
        RefundOrderRow order,
        IReadOnlyCollection<RefundTicketRow> tickets,
        CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT i.id AS OrderItemId, i.ticket_type_id AS TicketTypeId, i.quantity AS Quantity, i.price AS Price
            FROM ticketing.order_items i
            WHERE i.order_id = @OrderId
            """;

        IEnumerable<OrderLine> lines = await connection.QueryAsync<OrderLine>(
            new CommandDefinition(sql, new { OrderId = order.Id }, cancellationToken: cancellationToken));

        return TicketShares.Of(lines, order.NetPrice, order.Currency, tickets.Select(t => (t.Id, t.TicketTypeId)))
            .ToDictionary(s => s.TicketId, s => s.Amount);
    }

    internal static async Task<IReadOnlyList<RefundHistoryItem>> GetHistoryAsync(DbConnection connection, Guid orderId, CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT r.id AS Id, r.origin AS Origin, r.status AS Status, r.amount AS Amount, r.currency AS Currency,
                   (SELECT COUNT(*)::int FROM ticketing.order_refund_tickets rt WHERE rt.refund_id = r.id) AS Tickets,
                   r.reason AS Reason, r.decision_note AS Note, r.created_at_utc AS CreatedAtUtc, r.completed_at_utc AS CompletedAtUtc
            FROM ticketing.order_refunds r
            WHERE r.order_id = @OrderId
            ORDER BY r.created_at_utc DESC, r.id DESC
            """;

        IEnumerable<HistoryRow> rows = await connection.QueryAsync<HistoryRow>(
            new CommandDefinition(sql, new { OrderId = orderId }, cancellationToken: cancellationToken));

        return [.. rows.Select(r => new RefundHistoryItem(
            r.Id,
            ((OrderRefundOrigin)r.Origin).ToString(),
            ((OrderRefundStatus)r.Status).ToString(),
            r.Amount,
            r.Currency,
            r.Tickets,
            r.Reason,
            r.Note,
            r.CreatedAtUtc,
            r.CompletedAtUtc))];
    }

    private sealed record HistoryRow(
        Guid Id,
        int Origin,
        int Status,
        decimal Amount,
        string Currency,
        int Tickets,
        string? Reason,
        string? Note,
        DateTime CreatedAtUtc,
        DateTime? CompletedAtUtc);
}
