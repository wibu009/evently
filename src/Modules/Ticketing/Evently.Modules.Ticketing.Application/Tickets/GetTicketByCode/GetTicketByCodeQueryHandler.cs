using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Tickets.GetTicket;
using Evently.Modules.Ticketing.Domain.Tickets;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Application.Tickets.GetTicketByCode;

internal sealed class GetTicketByCodeQueryHandler(
    IDbConnectionFactory dbConnectionFactory,
    IOptions<TicketCodeOptions> codeOptions)
    : IQueryHandler<GetTicketByCodeQuery, TicketResponse>
{
    public async Task<Result<TicketResponse>> Handle(GetTicketByCodeQuery request, CancellationToken cancellationToken)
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
                 t.code AS {nameof(TicketResponse.Code)},
                 e.start_at_utc - make_interval(hours => @Hours) AS {nameof(TicketResponse.CodeVisibleFromUtc)},
                 t.created_at_utc AS {nameof(TicketResponse.CreatedAtUtc)}
             FROM ticketing.tickets t
             JOIN ticketing.events e ON e.id = t.event_id
             WHERE t.code = @Code AND (@CustomerId::uuid IS NULL OR t.customer_id = @CustomerId)
             """;
        
        TicketResponse? ticket = await connection.QuerySingleOrDefaultAsync<TicketResponse>(
            sql,
            new { request.Code, request.CustomerId, Hours = hours });
        
        return ticket ?? Result.Failure<TicketResponse>(TicketErrors.NotFound(request.Code));
    }
}