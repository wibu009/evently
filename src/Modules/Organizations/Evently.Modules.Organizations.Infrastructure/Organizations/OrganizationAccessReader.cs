using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Application.Abstractions.Organizations;

namespace Evently.Modules.Organizations.Infrastructure.Organizations;

internal sealed class OrganizationAccessReader(IDbConnectionFactory dbConnectionFactory) : IOrganizationAccessReader
{
    private const string Sql =
        """
        SELECT o.id AS OrganizationId, m.role AS Role, o.status AS Status
        FROM organizations.organizations o
        JOIN organizations.organization_members m ON m.organization_id = o.id AND m.user_id = @ActorId
        WHERE o.id = @Id
        """;

    public async Task<OrganizationAccessGrant?> ForOrganizationAsync(Guid actorId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        AccessRow? row = await connection.QuerySingleOrDefaultAsync<AccessRow>(
            new CommandDefinition(Sql, new { ActorId = actorId, Id = organizationId }, cancellationToken: cancellationToken));

        return row is null ? null : new OrganizationAccessGrant(row.OrganizationId, (OrganizationRole)row.Role, (OrganizationStatus)row.Status);
    }

    private sealed record AccessRow(Guid OrganizationId, int Role, int Status);
}
