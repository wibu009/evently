using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Domain.Orders;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Application.Statements;

/// <summary>
/// The fan's receipt for a paid (or refunded) order. The organizer is the seller of record, so the receipt is issued in
/// the seller's name as frozen on the order when it was placed; Evently appears only as the marketplace that took the
/// payment for the seller. Scoped to the buyer: someone else's order reads as not found. Orders that were never paid
/// (pending, expired, canceled) have no receipt.
/// </summary>
public sealed record GetOrderReceiptQuery(Guid OrderId, Guid CustomerId) : IQuery<OrderReceiptResponse>;

public sealed record OrderReceiptResponse(
    string ReceiptNumber,
    Guid OrderId,
    string Status,
    DateTime OrderedAtUtc,
    DateTime? PaidAtUtc,
    PartyResponse? Seller,
    PartyResponse Marketplace,
    ReceiptBuyer Buyer,
    IReadOnlyList<ReceiptLine> Lines,
    decimal Subtotal,
    decimal Discount,
    decimal Total,
    decimal Refunded,
    string Currency,
    string? PaymentReference,
    string TimeZone,
    string? PaymentProvider = null,
    bool DirectToSeller = false);

public sealed record ReceiptBuyer(string Name, string Email);

public sealed record ReceiptLine(string EventTitle, DateTime EventStartsAtUtc, string Venue, string TicketType, decimal Quantity, decimal UnitPrice, decimal Amount);

internal sealed class GetOrderReceiptQueryHandler(IDbConnectionFactory dbConnectionFactory, IOptions<PlatformEntityOptions> platform)
    : IQueryHandler<GetOrderReceiptQuery, OrderReceiptResponse>
{
    internal static readonly Error NotIssued = Error.Conflict(
        "Orders.ReceiptNotIssued",
        "A receipt is issued once the order is paid");

    public async Task<Result<OrderReceiptResponse>> Handle(GetOrderReceiptQuery request, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        const string orderSql =
            """
            SELECT o.id AS OrderId, o.organization_id AS OrganizationId, o.status AS Status, o.created_at_utc AS OrderedAtUtc,
                   o.total_price AS Total, o.discount_amount AS Discount, o.currency AS Currency, o.seller_snapshot::text AS SellerSnapshot,
                   c.first_name || ' ' || c.last_name AS BuyerName, c.email AS BuyerEmail,
                   p.paid_at_utc AS PaidAtUtc, COALESCE(p.amount_refunded, 0) AS Refunded,
                   p.transaction_reference AS PaymentReference, p.provider AS PaymentProvider,
                   (p.payment_connection_id IS NOT NULL) AS DirectToSeller
            FROM ticketing.orders o
            JOIN ticketing.customers c ON c.id = o.customer_id
            LEFT JOIN LATERAL (
                SELECT * FROM ticketing.payments pp WHERE pp.order_id = o.id AND pp.status = 1 ORDER BY pp.created_at_utc LIMIT 1
            ) p ON TRUE
            WHERE o.id = @OrderId AND o.customer_id = @CustomerId
            """;

        OrderRow? order = await connection.QuerySingleOrDefaultAsync<OrderRow>(
            new CommandDefinition(orderSql, request, cancellationToken: cancellationToken));
        if (order is null)
        {
            return Result.Failure<OrderReceiptResponse>(OrderErrors.NotFound(request.OrderId));
        }

        var status = (OrderStatus)order.Status;
        if (status is not (OrderStatus.Paid or OrderStatus.Refunded))
        {
            return Result.Failure<OrderReceiptResponse>(NotIssued);
        }

        const string linesSql =
            """
            SELECT e.title AS EventTitle, e.start_at_utc AS EventStartsAtUtc, e.location AS Venue, tt.name AS TicketType,
                   oi.quantity AS Quantity, oi.unit_price AS UnitPrice, oi.price AS Amount
            FROM ticketing.order_items oi
            JOIN ticketing.ticket_types tt ON tt.id = oi.ticket_type_id
            JOIN ticketing.events e ON e.id = tt.event_id
            WHERE oi.order_id = @OrderId
            ORDER BY e.title, tt.name
            """;

        List<ReceiptLine> lines = (await connection.QueryAsync<ReceiptLine>(
            new CommandDefinition(linesSql, new { request.OrderId }, cancellationToken: cancellationToken))).AsList();

        // The frozen parties; orders placed before snapshots existed fall back to the current seller details.
        var parties = DocumentParties.Parse(order.SellerSnapshot);
        PartyResponse? seller = parties?.Seller;
        string timeZone = parties?.TimeZone ?? "UTC";
        if (parties is null)
        {
            SellerRow? current = await connection.QuerySingleOrDefaultAsync<SellerRow>(new CommandDefinition(
                $"SELECT {SellerRow.Columns} FROM ticketing.sellers s WHERE s.organization_id = @OrganizationId",
                new { order.OrganizationId },
                cancellationToken: cancellationToken));
            seller = current?.ToParty();
            timeZone = current?.TimeZone ?? "UTC";
        }

        decimal subtotal = lines.Sum(l => l.Amount);

        return new OrderReceiptResponse(
            ReceiptNumber(order.OrderedAtUtc, order.OrderId),
            order.OrderId,
            status.ToString(),
            order.OrderedAtUtc,
            order.PaidAtUtc,
            seller,
            parties?.Marketplace ?? platform.Value.ToParty(),
            new ReceiptBuyer(order.BuyerName.Trim(), order.BuyerEmail),
            lines,
            subtotal,
            order.Discount,
            order.Total - order.Discount,
            order.Refunded,
            order.Currency,
            order.PaymentReference,
            timeZone,
            order.PaymentProvider,
            order.DirectToSeller);
    }

    /// <summary>Stable, human-readable and unique: year of the order plus the order id's random tail.</summary>
    internal static string ReceiptNumber(DateTime orderedAtUtc, Guid orderId) =>
        $"EV-{orderedAtUtc:yyyy}-{orderId.ToString("N")[^10..].ToUpperInvariant()}";

    private sealed record OrderRow(
        Guid OrderId,
        Guid OrganizationId,
        int Status,
        DateTime OrderedAtUtc,
        decimal Total,
        decimal Discount,
        string Currency,
        string? SellerSnapshot,
        string BuyerName,
        string BuyerEmail,
        DateTime? PaidAtUtc,
        decimal Refunded,
        string? PaymentReference,
        string? PaymentProvider,
        bool DirectToSeller);
}
