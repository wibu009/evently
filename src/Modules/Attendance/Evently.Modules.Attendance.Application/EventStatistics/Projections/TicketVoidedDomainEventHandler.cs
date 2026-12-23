using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Modules.Attendance.Domain.Tickets;

namespace Evently.Modules.Attendance.Application.EventStatistics.Projections;

internal sealed class TicketVoidedDomainEventHandler(
    IDbConnectionFactory dbConnectionFactory,
    IEventStatisticsRepository eventStatisticsRepository)
    : DomainEventHandler<TicketVoidedDomainEvent>
{
    public override async Task Handle(TicketVoidedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        const string sql =
            """
            SELECT COUNT(*)
            FROM attendance.tickets t
            WHERE t.event_id = @EventId AND t.voided_at_utc IS NULL
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);
        int ticketCount = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(sql, new { domainEvent.EventId }, cancellationToken: cancellationToken));

        EventStatistics eventStatistics = await eventStatisticsRepository.GetAsync(domainEvent.EventId, cancellationToken)
            ?? throw new InvalidOperationException($"EventStatistics with id {domainEvent.EventId} not found");
        eventStatistics.TicketsSold = ticketCount;

        await eventStatisticsRepository.ReplaceAsync(eventStatistics, cancellationToken);
    }
}
