using System.Data.Common;
using Dapper;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Tickets.GetTicket;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Application.Tickets.GetTicketsForOrder;

internal sealed class GetTicketsForOrderQueryHandler(
    IDbConnectionFactory dbConnectionFactory,
    IDateTimeProvider dateTimeProvider,
    IOptions<TicketCodeOptions> codeOptions)
    : IQueryHandler<GetTicketsForOrderQuery, IReadOnlyList<TicketResponse>>
{
    public async Task<Result<IReadOnlyList<TicketResponse>>> Handle(GetTicketsForOrderQuery request, CancellationToken cancellationToken)
    {
        int hours = codeOptions.Value.ShowHoursBeforeStart;
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);
        
        const string sql =
            $"""
             SELECT
                 t.id AS {nameof(TicketResponse.Id)},
                 t.customer_id AS {nameof(TicketResponse.CustomerId)},
                 t.order_id AS {nameof(TicketResponse.OrderId)},
                 t.event_id AS {nameof(TicketResponse.EventId)},
                 t.ticket_type_id AS {nameof(TicketResponse.TicketTypeId)},
                 CASE WHEN @CustomerId::uuid IS NULL OR e.start_at_utc <= @ShownUntilUtc THEN t.code END AS {nameof(TicketResponse.Code)},
                 e.start_at_utc - make_interval(hours => @Hours) AS {nameof(TicketResponse.CodeVisibleFromUtc)},
                 t.created_at_utc AS {nameof(TicketResponse.CreatedAtUtc)}
             FROM ticketing.tickets t
             JOIN ticketing.events e ON e.id = t.event_id
             WHERE t.order_id = @OrderId AND (@CustomerId::uuid IS NULL OR t.customer_id = @CustomerId)
             """;
        
        List<TicketResponse> tickets = (await connection.QueryAsync<TicketResponse>(
            sql,
            new { request.OrderId, request.CustomerId, ShownUntilUtc = dateTimeProvider.UtcNow.AddHours(hours), Hours = hours })).AsList();
        
        return tickets;
    }
}