using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;

namespace Evently.Modules.Organizations.Application.Organizations.GetMyOrganizations;

internal sealed class GetMyOrganizationsQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetMyOrganizationsQuery, IReadOnlyList<MyOrganizationResponse>>
{
    public async Task<Result<IReadOnlyList<MyOrganizationResponse>>> Handle(GetMyOrganizationsQuery request, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        const string sql =
            $"""
             SELECT
                 o.id AS {nameof(MyOrganizationResponse.Id)},
                 o.name AS {nameof(MyOrganizationResponse.Name)},
                 o.slug AS {nameof(MyOrganizationResponse.Slug)},
                 CASE o.status WHEN 1 THEN 'Verified' WHEN 2 THEN 'Suspended' ELSE 'Unverified' END AS {nameof(MyOrganizationResponse.Status)},
                 CASE m.role WHEN 1 THEN 'Manager' WHEN 2 THEN 'Finance' WHEN 3 THEN 'DoorStaff' ELSE 'Owner' END AS {nameof(MyOrganizationResponse.Role)}
             FROM organizations.organization_members m
             JOIN organizations.organizations o ON o.id = m.organization_id
             WHERE m.user_id = @ActorId
             ORDER BY o.name
             """;

        IEnumerable<MyOrganizationResponse> rows = await connection.QueryAsync<MyOrganizationResponse>(
            new CommandDefinition(sql, request, cancellationToken: cancellationToken));

        return rows.AsList();
    }
}
