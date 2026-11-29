using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;

namespace Evently.Modules.Ticketing.Application.Events.GetAvailability;

internal sealed class GetEventAvailabilityQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetEventAvailabilityQuery, EventAvailabilityResponse>
{
    public async Task<Result<EventAvailabilityResponse>> Handle(GetEventAvailabilityQuery request, CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT tt.id AS TicketTypeId, tt.quantity AS Capacity, GREATEST(tt.available_quantity, 0) AS Available
            FROM ticketing.ticket_types tt
            WHERE tt.event_id = @EventId
            ORDER BY tt.price
            """;
        const string saleSql =
            """
            SELECT NOT e.canceled AND NOT EXISTS (
                SELECT 1 FROM ticketing.organizations o WHERE o.organization_id = e.organization_id AND o.status = 2)
            FROM ticketing.events e WHERE e.id = @EventId
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        bool? onSale = await connection.ExecuteScalarAsync<bool?>(new CommandDefinition(saleSql, request, cancellationToken: cancellationToken));
        IEnumerable<TierAvailabilityResponse> tiers = await connection.QueryAsync<TierAvailabilityResponse>(
            new CommandDefinition(sql, request, cancellationToken: cancellationToken));

        return new EventAvailabilityResponse(request.EventId, onSale ?? false, tiers.AsList());
    }
}
