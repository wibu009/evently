using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;

namespace Evently.Modules.Ticketing.Infrastructure.Organizations;

internal sealed class OrganizationStatusStore(IDbConnectionFactory dbConnectionFactory) : IOrganizationStatusStore
{
    public async Task ApplyAsync(Guid organizationId, OrganizationStatus status, DateTime changedAtUtc, CancellationToken cancellationToken)
    {
        const string sql =
            """
            INSERT INTO ticketing.organizations (organization_id, status, changed_at_utc)
            VALUES (@OrganizationId, @Status, @ChangedAtUtc)
            ON CONFLICT (organization_id) DO UPDATE
            SET status = EXCLUDED.status, changed_at_utc = EXCLUDED.changed_at_utc
            WHERE ticketing.organizations.changed_at_utc < EXCLUDED.changed_at_utc
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { OrganizationId = organizationId, Status = (int)status, ChangedAtUtc = changedAtUtc },
            cancellationToken: cancellationToken));
    }

    public async Task<bool> IsSuspendedAsync(Guid organizationId, CancellationToken cancellationToken)
    {
        const string sql = "SELECT EXISTS (SELECT 1 FROM ticketing.organizations WHERE organization_id = @OrganizationId AND status = 2)";

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(sql, new { OrganizationId = organizationId }, cancellationToken: cancellationToken));
    }

    public async Task<bool> IsVerifiedAsync(Guid organizationId, CancellationToken cancellationToken)
    {
        const string sql = "SELECT EXISTS (SELECT 1 FROM ticketing.organizations WHERE organization_id = @OrganizationId AND status = 1)";

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(sql, new { OrganizationId = organizationId }, cancellationToken: cancellationToken));
    }
}
