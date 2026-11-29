using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;

namespace Evently.Modules.Ticketing.Application.Statements;

public sealed record GetEventTransactionsEvidenceQuery(Guid EventId) : IQuery<EventTransactionsEvidenceResponse>;

public sealed record EventTransactionsEvidenceResponse(
    Guid EventId,
    DateTime GeneratedAtUtc,
    IReadOnlyList<EventTransactionEvidenceLine> Transactions);

public sealed record EventTransactionEvidenceLine(
    Guid OrderId,
    string ReceiptNumber,
    Guid CustomerId,
    string CustomerEmail,
    string OrderStatus,
    decimal OrderNetPrice,
    string Currency,
    string? PaymentProvider,
    Guid? PaymentConnectionId,
    string? TransactionReference,
    string? PaymentStatus,
    decimal? AmountRefunded,
    DateTime CreatedAtUtc,
    DateTime? PaidAtUtc);

internal sealed class GetEventTransactionsEvidenceQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetEventTransactionsEvidenceQuery, EventTransactionsEvidenceResponse>
{
    public async Task<Result<EventTransactionsEvidenceResponse>> Handle(
        GetEventTransactionsEvidenceQuery request,
        CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT DISTINCT o.id AS OrderId, o.created_at_utc AS CreatedAtUtc, o.customer_id AS CustomerId,
                   c.email AS CustomerEmail, o.status AS OrderStatusCode,
                   GREATEST(0, o.total_price - o.discount_amount) AS OrderNetPrice,
                   o.currency AS Currency, p.provider AS PaymentProvider, p.payment_connection_id AS PaymentConnectionId,
                   p.transaction_reference AS TransactionReference, p.status AS PaymentStatusCode,
                   p.amount_refunded AS AmountRefunded, p.paid_at_utc AS PaidAtUtc
            FROM ticketing.orders o
            JOIN ticketing.order_items oi ON oi.order_id = o.id
            JOIN ticketing.ticket_types tt ON tt.id = oi.ticket_type_id
            JOIN ticketing.customers c ON c.id = o.customer_id
            LEFT JOIN LATERAL (
                SELECT * FROM ticketing.payments pp WHERE pp.order_id = o.id ORDER BY pp.created_at_utc DESC LIMIT 1
            ) p ON TRUE
            WHERE tt.event_id = @EventId
            ORDER BY o.created_at_utc DESC
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        List<EvidenceRow> rows = (await connection.QueryAsync<EvidenceRow>(
            new CommandDefinition(sql, new { request.EventId }, cancellationToken: cancellationToken))).AsList();

        var lines = rows
            .Select(r => new EventTransactionEvidenceLine(
                r.OrderId,
                GetOrderReceiptQueryHandler.ReceiptNumber(r.CreatedAtUtc, r.OrderId),
                r.CustomerId,
                r.CustomerEmail,
                ((Domain.Orders.OrderStatus)r.OrderStatusCode).ToString(),
                r.OrderNetPrice,
                r.Currency,
                r.PaymentProvider,
                r.PaymentConnectionId,
                r.TransactionReference,
                r.PaymentStatusCode is null ? null : ((Domain.Payments.PaymentStatus)r.PaymentStatusCode.Value).ToString(),
                r.AmountRefunded,
                r.CreatedAtUtc,
                r.PaidAtUtc))
            .ToList();

        return new EventTransactionsEvidenceResponse(request.EventId, DateTime.UtcNow, lines);
    }

    private sealed record EvidenceRow(
        Guid OrderId,
        DateTime CreatedAtUtc,
        Guid CustomerId,
        string CustomerEmail,
        int OrderStatusCode,
        decimal OrderNetPrice,
        string Currency,
        string? PaymentProvider,
        Guid? PaymentConnectionId,
        string? TransactionReference,
        int? PaymentStatusCode,
        decimal? AmountRefunded,
        DateTime? PaidAtUtc);
}
