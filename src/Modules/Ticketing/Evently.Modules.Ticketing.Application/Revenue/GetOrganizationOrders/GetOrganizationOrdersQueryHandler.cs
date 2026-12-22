using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Application.Privacy;
using Evently.Common.Application.Pagination;
using Evently.Common.Domain;

namespace Evently.Modules.Ticketing.Application.Revenue.GetOrganizationOrders;

internal sealed class GetOrganizationOrdersQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetOrganizationOrdersQuery, OrganizationOrdersPage>
{
    public async Task<Result<OrganizationOrdersPage>> Handle(GetOrganizationOrdersQuery request, CancellationToken cancellationToken)
    {
        int limit = Math.Clamp(request.Limit, 1, 100);
        var cursor = KeysetCursor.Decode(request.Cursor);

        // Order status: 0 Pending 1 Paid 2 Refunded 3 Canceled 4 Expired. Payment: 0 Pending 1 Succeeded 2 Failed 3 Canceled.
        const string sql =
            """
            SELECT o.id AS OrderId, c.email AS BuyerEmail, c.first_name || ' ' || c.last_name AS BuyerName,
                   CASE o.status WHEN 0 THEN 'Pending' WHEN 1 THEN 'Paid' WHEN 2 THEN 'Refunded' WHEN 3 THEN 'Canceled' ELSE 'Expired' END AS Status,
                   o.total_price AS Total, o.discount_amount AS Discount, o.currency AS Currency,
                   (SELECT COALESCE(SUM(oi.quantity), 0) FROM ticketing.order_items oi WHERE oi.order_id = o.id) AS Tickets,
                   o.created_at_utc AS CreatedAtUtc,
                   p.id AS PaymentId,
                   CASE
                       WHEN p.id IS NULL THEN NULL
                       WHEN p.status = 1 AND COALESCE(p.amount_refunded, 0) >= p.amount AND p.amount > 0 THEN 'Refunded'
                       WHEN p.status = 1 AND COALESCE(p.amount_refunded, 0) > 0 THEN 'PartiallyRefunded'
                       WHEN p.status = 1 THEN 'Succeeded' WHEN p.status = 2 THEN 'Failed' WHEN p.status = 3 THEN 'Canceled'
                       ELSE 'Pending' END AS PaymentStatus,
                   CASE WHEN p.status = 1 THEN p.amount - COALESCE(p.amount_refunded, 0) ELSE 0 END AS Refundable,
                   (SELECT COALESCE(SUM(l.fee), 0) FROM ticketing.revenue_ledger l WHERE l.order_id = o.id) AS PlatformFee
            FROM ticketing.orders o
            JOIN ticketing.customers c ON c.id = o.customer_id
            LEFT JOIN ticketing.payments p ON p.order_id = o.id
            WHERE o.organization_id = @OrganizationId
              AND (@EventId::uuid IS NULL OR EXISTS (
                    SELECT 1 FROM ticketing.order_items oi JOIN ticketing.ticket_types tt ON tt.id = oi.ticket_type_id
                    WHERE oi.order_id = o.id AND tt.event_id = @EventId))
              AND (@CursorAt::timestamptz IS NULL OR (o.created_at_utc, o.id) < (@CursorAt, @CursorId))
            ORDER BY o.created_at_utc DESC, o.id DESC
            LIMIT @Take
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        List<OrganizationOrderResponse> rows = (await connection.QueryAsync<OrganizationOrderResponse>(new CommandDefinition(
            sql,
            new { request.OrganizationId, request.EventId, CursorAt = cursor?.At, CursorId = cursor?.Id, Take = limit + 1 },
            cancellationToken: cancellationToken))).AsList();

        string? next = rows.Count > limit ? KeysetCursor.Encode(rows[limit - 1].CreatedAtUtc, rows[limit - 1].OrderId) : null;

        return new OrganizationOrdersPage([.. rows.Take(limit).Select(o => o with { BuyerEmail = PersonalDataMask.Email(o.BuyerEmail) ?? string.Empty })], next);
    }
}
