using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Organizations.Application.Organizations.GetPlatformOrganizations;

internal sealed class GetPlatformOrganizationsQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetPlatformOrganizationsQuery, IReadOnlyList<PlatformOrganizationResponse>>
{
    public async Task<Result<IReadOnlyList<PlatformOrganizationResponse>>> Handle(
        GetPlatformOrganizationsQuery request,
        CancellationToken cancellationToken)
    {
        int? status = Enum.TryParse(request.Status, ignoreCase: true, out OrganizationStatus parsed) ? (int)parsed : null;
        string? search = string.IsNullOrWhiteSpace(request.Search) ? null : $"%{request.Search.Trim()}%";

        const string sql =
            $"""
             SELECT
                 o.id AS {nameof(PlatformOrganizationResponse.Id)},
                 o.name AS {nameof(PlatformOrganizationResponse.Name)},
                 o.slug AS {nameof(PlatformOrganizationResponse.Slug)},
                 CASE o.status WHEN 1 THEN 'Verified' WHEN 2 THEN 'Suspended' ELSE 'Unverified' END AS {nameof(PlatformOrganizationResponse.Status)},
                 o.status_reason AS {nameof(PlatformOrganizationResponse.StatusReason)},
                 o.created_at_utc AS {nameof(PlatformOrganizationResponse.CreatedAtUtc)},
                 (SELECT COUNT(*) FROM organizations.organization_members m WHERE m.organization_id = o.id AND m.user_id IS NOT NULL)::int AS {nameof(PlatformOrganizationResponse.Members)},
                 (SELECT COUNT(*) FROM organizations.organization_events e WHERE e.organization_id = o.id)::int AS {nameof(PlatformOrganizationResponse.Events)},
                 (SELECT COUNT(*) FROM organizations.organization_events e WHERE e.organization_id = o.id AND e.status = 1
                    AND COALESCE(e.end_at_utc, e.start_at_utc) > now())::int AS {nameof(PlatformOrganizationResponse.LiveEvents)},
                 o.verification_requested_at_utc AS {nameof(PlatformOrganizationResponse.VerificationRequestedAtUtc)},
                 o.verification_request_note AS {nameof(PlatformOrganizationResponse.VerificationRequestNote)}
             FROM organizations.organizations o
             WHERE (@Status::int IS NULL OR o.status = @Status)
               AND (@Search::text IS NULL OR o.name ILIKE @Search OR o.slug ILIKE @Search)
             ORDER BY (o.verification_requested_at_utc IS NULL), o.verification_requested_at_utc, o.created_at_utc DESC
             LIMIT 200
             """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        IEnumerable<PlatformOrganizationResponse> rows = await connection.QueryAsync<PlatformOrganizationResponse>(
            new CommandDefinition(sql, new { Status = status, Search = search }, cancellationToken: cancellationToken));

        return rows.AsList();
    }
}
