using System.Data.Common;
using Dapper;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;

namespace Evently.Modules.Ticketing.Application.Tickets.Transfers.GetMyTransfers;

internal sealed class GetMyTransfersQueryHandler(IDbConnectionFactory dbConnectionFactory, IDateTimeProvider dateTimeProvider)
    : IQueryHandler<GetMyTransfersQuery, IReadOnlyList<TicketTransferResponse>>
{
    public async Task<Result<IReadOnlyList<TicketTransferResponse>>> Handle(GetMyTransfersQuery request, CancellationToken cancellationToken)
    {
        // A pending offer past its deadline reads as Expired even before the job closes it.
        const string sql =
            """
            SELECT t.id AS Id, t.ticket_id AS TicketId, t.event_id AS EventId, e.title AS EventTitle, e.start_at_utc AS EventStartsAtUtc,
                   tt.name AS TicketTypeName,
                   CASE WHEN t.from_customer_id = @CustomerId THEN 'Outgoing' ELSE 'Incoming' END AS Direction,
                   c.first_name || ' ' || c.last_name AS FromName,
                   t.recipient_email AS RecipientEmail,
                   CASE
                       WHEN t.status = 0 AND t.expires_at_utc <= @Now THEN 'Expired'
                       WHEN t.status = 0 THEN 'Pending' WHEN t.status = 1 THEN 'Accepted' WHEN t.status = 2 THEN 'Declined'
                       WHEN t.status = 3 THEN 'Canceled' ELSE 'Expired' END AS Status,
                   t.message AS Message, t.created_at_utc AS CreatedAtUtc, t.expires_at_utc AS ExpiresAtUtc, t.completed_at_utc AS CompletedAtUtc
            FROM ticketing.ticket_transfers t
            JOIN ticketing.events e ON e.id = t.event_id
            JOIN ticketing.tickets tk ON tk.id = t.ticket_id
            JOIN ticketing.ticket_types tt ON tt.id = tk.ticket_type_id
            JOIN ticketing.customers c ON c.id = t.from_customer_id
            WHERE t.from_customer_id = @CustomerId OR (@Email::text IS NOT NULL AND t.recipient_email = @Email)
            ORDER BY t.created_at_utc DESC
            LIMIT 100
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        IEnumerable<TicketTransferResponse> rows = await connection.QueryAsync<TicketTransferResponse>(new CommandDefinition(
            sql,
            new { request.CustomerId, Email = request.VerifiedEmail?.Trim().ToLowerInvariant(), Now = dateTimeProvider.UtcNow },
            cancellationToken: cancellationToken));

        return rows.AsList();
    }
}
