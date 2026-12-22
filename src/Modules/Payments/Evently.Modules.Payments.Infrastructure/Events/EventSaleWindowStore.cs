using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Modules.Payments.Application.Abstractions.Events;

namespace Evently.Modules.Payments.Infrastructure.Events;

internal sealed class EventSaleWindowStore(IDbConnectionFactory dbConnectionFactory) : IEventSaleWindowStore
{
    public async Task UpsertAsync(Guid eventId, Guid organizationId, DateTime startAtUtc, CancellationToken cancellationToken)
    {
        const string sql =
            """
            INSERT INTO payments.events (event_id, organization_id, start_at_utc, canceled, taken_down)
            VALUES (@EventId, @OrganizationId, @StartAtUtc, FALSE, FALSE)
            ON CONFLICT (event_id) DO UPDATE
            SET organization_id = EXCLUDED.organization_id, start_at_utc = EXCLUDED.start_at_utc
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { EventId = eventId, OrganizationId = organizationId, StartAtUtc = startAtUtc },
            cancellationToken: cancellationToken));
    }

    public async Task RescheduleAsync(Guid eventId, DateTime startAtUtc, CancellationToken cancellationToken)
    {
        const string sql = "UPDATE payments.events SET start_at_utc = @StartAtUtc WHERE event_id = @EventId";

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { EventId = eventId, StartAtUtc = startAtUtc },
            cancellationToken: cancellationToken));
    }

    public async Task MarkCanceledAsync(Guid eventId, CancellationToken cancellationToken)
    {
        const string sql = "UPDATE payments.events SET canceled = TRUE WHERE event_id = @EventId";

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(sql, new { EventId = eventId }, cancellationToken: cancellationToken));
    }

    public async Task MarkTakenDownAsync(Guid eventId, CancellationToken cancellationToken)
    {
        const string sql = "UPDATE payments.events SET taken_down = TRUE WHERE event_id = @EventId";

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(sql, new { EventId = eventId }, cancellationToken: cancellationToken));
    }
}
