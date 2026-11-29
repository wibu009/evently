using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Attendance.Application.Abstractions.Organizations;

namespace Evently.Modules.Attendance.Infrastructure.Organizations;

internal sealed class OrganizationAccessReader(IDbConnectionFactory dbConnectionFactory) : IOrganizationAccessReader
{
    public async Task<OrganizationRole?> ForEventAsync(Guid actorId, Guid eventId, CancellationToken cancellationToken)
    {
        if (actorId == Guid.Empty)
        {
            return null;
        }

        // One primary-key join per scan: cheap enough for gate throughput.
        const string sql =
            """
            SELECT m.role FROM attendance.events e
            JOIN attendance.organization_members m ON m.organization_id = e.organization_id
            WHERE e.id = @EventId AND m.user_id = @ActorId AND m.is_member
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        int? role = await connection.QuerySingleOrDefaultAsync<int?>(
            new CommandDefinition(sql, new { ActorId = actorId, EventId = eventId }, cancellationToken: cancellationToken));

        return role is null ? null : (OrganizationRole)role.Value;
    }
}
