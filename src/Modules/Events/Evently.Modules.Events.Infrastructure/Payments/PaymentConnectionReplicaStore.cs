using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Modules.Events.Application.Abstractions.Payments;
using Evently.Modules.Events.Domain.Payments;
using Evently.Modules.Events.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Events.Infrastructure.Payments;

internal sealed class PaymentConnectionReplicaStore(
    EventsDbContext context,
    IDbConnectionFactory dbConnectionFactory) : IPaymentConnectionReplicaStore
{
    public async Task ApplyAsync(
        Guid connectionId,
        Guid organizationId,
        int status,
        string supportedCurrencies,
        DateTime changedAtUtc,
        CancellationToken cancellationToken)
    {
        // Events can arrive late or twice: only a newer change replaces what is stored.
        const string sql =
            """
            INSERT INTO events.payment_connections (id, organization_id, status, supported_currencies, changed_at_utc)
            VALUES (@ConnectionId, @OrganizationId, @Status, @SupportedCurrencies, @ChangedAtUtc)
            ON CONFLICT (id) DO UPDATE
            SET status = EXCLUDED.status,
                supported_currencies = EXCLUDED.supported_currencies,
                changed_at_utc = EXCLUDED.changed_at_utc
            WHERE events.payment_connections.changed_at_utc < EXCLUDED.changed_at_utc
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                ConnectionId = connectionId,
                OrganizationId = organizationId,
                Status = status,
                SupportedCurrencies = supportedCurrencies,
                ChangedAtUtc = changedAtUtc
            },
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<PaymentConnectionReplica>> GetActiveAsync(Guid organizationId, CancellationToken cancellationToken) =>
        await context.PaymentConnections
            .AsNoTracking()
            .Where(c => c.OrganizationId == organizationId && c.Status == PaymentConnectionReplica.ActiveStatus)
            .ToListAsync(cancellationToken);
}
