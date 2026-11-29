using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Discovery.GetOrganizer;

internal sealed class GetOrganizerQueryHandler(IDbConnectionFactory dbConnectionFactory) : IQueryHandler<GetOrganizerQuery, OrganizerResponse>
{
    public async Task<Result<OrganizerResponse>> Handle(GetOrganizerQuery request, CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT o.id AS Id, o.name AS Name, o.slug AS Slug, o.description AS Description, (o.status = 1) AS Verified,
                   (SELECT COUNT(*) FROM events.events e WHERE e.organization_id = o.id AND e.status = 1
                      AND COALESCE(e.end_at_utc, e.start_at_utc) > now())::int AS UpcomingEvents,
                   COALESCE((SELECT SUM(s.tickets) FROM events.event_sales_days s JOIN events.events e ON e.id = s.event_id
                      WHERE e.organization_id = o.id), 0) AS TicketsSold
            FROM events.organizations o
            WHERE o.slug = @Slug AND o.status <> 2
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        OrganizerResponse? organizer = await connection.QuerySingleOrDefaultAsync<OrganizerResponse>(
            new CommandDefinition(sql, new { Slug = request.Slug.Trim().ToLowerInvariant() }, cancellationToken: cancellationToken));

        return organizer is null ? Result.Failure<OrganizerResponse>(OrganizationErrors.AccessDenied) : organizer;
    }
}
