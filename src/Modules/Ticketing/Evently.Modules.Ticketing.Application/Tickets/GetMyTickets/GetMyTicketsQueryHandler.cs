using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;

namespace Evently.Modules.Ticketing.Application.Tickets.GetMyTickets;

internal sealed class GetMyTicketsQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetMyTicketsQuery, IReadOnlyList<MyTicketResponse>>
{
    public async Task<Result<IReadOnlyList<MyTicketResponse>>> Handle(GetMyTicketsQuery request, CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT t.id AS Id, t.order_id AS OrderId, t.event_id AS EventId, t.ticket_type_id AS TicketTypeId, t.code AS Code,
                   t.created_at_utc AS CreatedAtUtc, t.archived AS Archived,
                   EXISTS (SELECT 1 FROM ticketing.ticket_transfers x WHERE x.ticket_id = t.id AND x.status = 0 AND x.expires_at_utc > now()) AS TransferPending,
                   (o.customer_id <> t.customer_id) AS ReceivedByTransfer
            FROM ticketing.tickets t
            JOIN ticketing.orders o ON o.id = t.order_id
            JOIN ticketing.events e ON e.id = t.event_id
            WHERE t.customer_id = @CustomerId
            ORDER BY t.archived, e.start_at_utc, t.created_at_utc
            LIMIT 500
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        IEnumerable<MyTicketResponse> rows = await connection.QueryAsync<MyTicketResponse>(
            new CommandDefinition(sql, request, cancellationToken: cancellationToken));

        return rows.AsList();
    }
}
