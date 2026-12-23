using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Common.Application.Privacy;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Domain.Refunds;

namespace Evently.Modules.Ticketing.Application.Refunds.GetRefundRequests;

/// <summary>What waits for the organizer: requests to answer and refunds to pay by hand, the oldest first.</summary>
public sealed record GetRefundRequestsQuery(Guid ActorId, Guid OrganizationId) : IQuery<IReadOnlyList<RefundTask>>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ViewSales;
}

/// <param name="Status">Requested or SellerMustPay (<see cref="OrderRefundStatus"/>).</param>
/// <param name="BuyerEmail">Masked, as in the order list.</param>
public sealed record RefundTask(
    Guid RefundId,
    Guid OrderId,
    Guid? PaymentId,
    string Status,
    string EventTitle,
    string BuyerName,
    string BuyerEmail,
    int Tickets,
    decimal Amount,
    string Currency,
    string? Reason,
    DateTime CreatedAtUtc);

internal sealed class GetRefundRequestsQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetRefundRequestsQuery, IReadOnlyList<RefundTask>>
{
    private const int MaxItems = 100;

    public async Task<Result<IReadOnlyList<RefundTask>>> Handle(GetRefundRequestsQuery request, CancellationToken cancellationToken)
    {
        // A requested ticket may have been given back another way since: only the rest still counts.
        const string sql =
            """
            SELECT r.id AS RefundId, r.order_id AS OrderId, p.id AS PaymentId,
                   CASE r.status WHEN 0 THEN 'Requested' ELSE 'SellerMustPay' END AS Status,
                   COALESCE((SELECT e.title FROM ticketing.tickets t JOIN ticketing.events e ON e.id = t.event_id
                             WHERE t.order_id = r.order_id ORDER BY t.id LIMIT 1), '') AS EventTitle,
                   c.first_name || ' ' || c.last_name AS BuyerName, c.email AS BuyerEmail,
                   open.tickets AS Tickets, CASE r.status WHEN 0 THEN open.amount ELSE r.amount END AS Amount,
                   r.currency AS Currency, r.reason AS Reason, r.created_at_utc AS CreatedAtUtc
            FROM ticketing.order_refunds r
            JOIN ticketing.customers c ON c.id = r.customer_id
            LEFT JOIN LATERAL (
                SELECT pp.id FROM ticketing.payments pp WHERE pp.order_id = r.order_id ORDER BY pp.created_at_utc LIMIT 1) p ON TRUE
            CROSS JOIN LATERAL (
                SELECT COUNT(*)::int AS tickets, COALESCE(SUM(rt.amount), 0) AS amount
                FROM ticketing.order_refund_tickets rt JOIN ticketing.tickets t ON t.id = rt.ticket_id
                WHERE rt.refund_id = r.id AND (r.status <> 0 OR NOT t.archived)) open
            WHERE r.organization_id = @OrganizationId AND r.status IN (0, 3)
            ORDER BY r.created_at_utc, r.id
            LIMIT @MaxItems
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);
        IEnumerable<RefundTask> rows = await connection.QueryAsync<RefundTask>(
            new CommandDefinition(sql, new { request.OrganizationId, MaxItems }, cancellationToken: cancellationToken));

        return Result.Success<IReadOnlyList<RefundTask>>([.. rows.Select(r => r with { BuyerEmail = PersonalDataMask.Email(r.BuyerEmail) ?? string.Empty })]);
    }
}
