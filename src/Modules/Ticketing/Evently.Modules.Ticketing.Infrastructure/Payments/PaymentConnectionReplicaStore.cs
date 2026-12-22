using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Ticketing.Infrastructure.Payments;

internal sealed class PaymentConnectionReplicaStore(
    TicketingDbContext context,
    IDbConnectionFactory dbConnectionFactory) : IPaymentConnectionReplicaStore
{
    public async Task ApplyAsync(
        Guid connectionId,
        Guid organizationId,
        string provider,
        int mode,
        int status,
        string supportedCurrencies,
        bool splitsPlatformFee,
        DateTime? activeFromUtc,
        DateTime changedAtUtc,
        CancellationToken cancellationToken)
    {
        const string sql =
            """
            INSERT INTO ticketing.payment_connections (
                id, organization_id, provider, mode, status, supported_currencies, splits_platform_fee, active_from_utc, changed_at_utc)
            VALUES (
                @ConnectionId, @OrganizationId, @Provider, @Mode, @Status, @SupportedCurrencies, @SplitsPlatformFee, @ActiveFromUtc, @ChangedAtUtc)
            ON CONFLICT (id) DO UPDATE
            SET provider = EXCLUDED.provider,
                mode = EXCLUDED.mode,
                status = EXCLUDED.status,
                supported_currencies = EXCLUDED.supported_currencies,
                splits_platform_fee = EXCLUDED.splits_platform_fee,
                active_from_utc = EXCLUDED.active_from_utc,
                changed_at_utc = EXCLUDED.changed_at_utc
            WHERE ticketing.payment_connections.changed_at_utc < EXCLUDED.changed_at_utc
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                ConnectionId = connectionId,
                OrganizationId = organizationId,
                Provider = provider,
                Mode = mode,
                Status = status,
                SupportedCurrencies = supportedCurrencies,
                SplitsPlatformFee = splitsPlatformFee,
                ActiveFromUtc = activeFromUtc,
                ChangedAtUtc = changedAtUtc
            },
            cancellationToken: cancellationToken));
    }

    public async Task<PaymentConnectionReplica?> GetActiveForOrganizationAsync(
        Guid organizationId,
        string currency,
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        List<PaymentConnectionReplica> active = await context.PaymentConnections
            .AsNoTracking()
            .Where(c => c.OrganizationId == organizationId && c.Status == 1 && c.ActiveFromUtc <= utcNow)
            .OrderByDescending(c => c.ActiveFromUtc)
            .ToListAsync(cancellationToken);

        return active.FirstOrDefault(c => c.SupportsCurrency(currency));
    }
}
