using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;

namespace Evently.Modules.Events.Application.Discovery.RecordEventSales;

internal sealed class RecordEventSalesCommandHandler(IDbConnectionFactory dbConnectionFactory) : ICommandHandler<RecordEventSalesCommand>
{
    public async Task<Result> Handle(RecordEventSalesCommand request, CancellationToken cancellationToken)
    {
        // Atomic increment; the inbox guarantees each sale message is applied once.
        const string sql =
            """
            INSERT INTO events.event_sales_days (event_id, day, tickets)
            VALUES (@EventId, @Day, @Quantity)
            ON CONFLICT (event_id, day) DO UPDATE SET tickets = events.event_sales_days.tickets + EXCLUDED.tickets
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { request.EventId, Day = request.Day.ToDateTime(TimeOnly.MinValue), request.Quantity },
            cancellationToken: cancellationToken));

        return Result.Success();
    }
}
