using System.Data.Common;
using Dapper;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Domain.Tickets;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Application.Tickets.GetTicket;

internal sealed class GetTicketQueryHandler(
    IDbConnectionFactory dbConnectionFactory,
    IDateTimeProvider dateTimeProvider,
    IOptions<TicketCodeOptions> codeOptions)
    : IQueryHandler<GetTicketQuery, TicketResponse>
{
    public async Task<Result<TicketResponse>> Handle(GetTicketQuery request, CancellationToken cancellationToken)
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
             WHERE t.id = @TicketId AND (@CustomerId::uuid IS NULL OR t.customer_id = @CustomerId)
             """;
        
        TicketResponse? ticket = await connection.QuerySingleOrDefaultAsync<TicketResponse>(
            sql,
            new { request.TicketId, request.CustomerId, ShownUntilUtc = dateTimeProvider.UtcNow.AddHours(hours), Hours = hours });
        
        return ticket ?? Result.Failure<TicketResponse>(TicketErrors.NotFound(request.TicketId));
    }
}
