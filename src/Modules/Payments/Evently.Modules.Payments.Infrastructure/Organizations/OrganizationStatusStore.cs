using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Payments.Application.Abstractions.Organizations;

namespace Evently.Modules.Payments.Infrastructure.Organizations;

internal sealed class OrganizationStatusStore(IDbConnectionFactory dbConnectionFactory) : IOrganizationStatusStore
{
    public async Task ApplyAsync(Guid organizationId, OrganizationStatus status, DateTime changedAtUtc, CancellationToken cancellationToken)
    {
        const string sql =
            """
            INSERT INTO payments.organizations (organization_id, status, changed_at_utc)
            VALUES (@OrganizationId, @Status, @ChangedAtUtc)
            ON CONFLICT (organization_id) DO UPDATE
            SET status = EXCLUDED.status, changed_at_utc = EXCLUDED.changed_at_utc
            WHERE payments.organizations.changed_at_utc < EXCLUDED.changed_at_utc
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { OrganizationId = organizationId, Status = (int)status, ChangedAtUtc = changedAtUtc },
            cancellationToken: cancellationToken));
    }
}
