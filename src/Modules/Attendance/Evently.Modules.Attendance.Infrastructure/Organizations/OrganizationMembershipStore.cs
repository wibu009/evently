using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Attendance.Application.Abstractions.Organizations;

namespace Evently.Modules.Attendance.Infrastructure.Organizations;

internal sealed class OrganizationMembershipStore(IDbConnectionFactory dbConnectionFactory) : IOrganizationMembershipStore
{
    public async Task ApplyAsync(
        Guid organizationId,
        Guid userId,
        OrganizationRole role,
        bool isMember,
        DateTime changedAtUtc,
        CancellationToken cancellationToken)
    {
        // Last-writer-wins by the source timestamp: a delayed older message never overrides a newer one.
        const string sql =
            """
            INSERT INTO attendance.organization_members (organization_id, user_id, role, is_member, changed_at_utc)
            VALUES (@OrganizationId, @UserId, @Role, @IsMember, @ChangedAtUtc)
            ON CONFLICT (user_id, organization_id) DO UPDATE
            SET role = EXCLUDED.role, is_member = EXCLUDED.is_member, changed_at_utc = EXCLUDED.changed_at_utc
            WHERE attendance.organization_members.changed_at_utc < EXCLUDED.changed_at_utc
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { OrganizationId = organizationId, UserId = userId, Role = (int)role, IsMember = isMember, ChangedAtUtc = changedAtUtc },
            cancellationToken: cancellationToken));
    }
}
