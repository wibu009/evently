using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Tickets.GetTicket;

namespace Evently.Modules.Ticketing.Application.Tickets.GetTicketsForOrder;

internal sealed class GetTicketsForOrderQueryHandler(
    IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetTicketsForOrderQuery, IReadOnlyList<TicketResponse>>
{
    public async Task<Result<IReadOnlyList<TicketResponse>>> Handle(GetTicketsForOrderQuery request, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);
        
        const string sql =
            $"""
             SELECT
                 id AS {nameof(TicketResponse.Id)},
                 customer_id AS {nameof(TicketResponse.CustomerId)},
                 order_id AS {nameof(TicketResponse.OrderId)},
                 event_id AS {nameof(TicketResponse.EventId)},
                 ticket_type_id AS {nameof(TicketResponse.TicketTypeId)},
                 code AS {nameof(TicketResponse.Code)},
                 created_at_utc AS {nameof(TicketResponse.CreatedAtUtc)}
             FROM ticketing.tickets
             WHERE order_id = @OrderId AND (@CustomerId::uuid IS NULL OR customer_id = @CustomerId) AND (@CustomerId::uuid IS NULL OR customer_id = @CustomerId) AND (@CustomerId::uuid IS NULL OR customer_id = @CustomerId)
             """;
        
        List<TicketResponse> tickets = (await connection.QueryAsync<TicketResponse>(sql, request)).AsList();
        
        return tickets;
    }
}