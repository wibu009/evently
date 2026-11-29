using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Events.GetEvents;

namespace Evently.Modules.Events.Application.Organizations.GetOrganizationEvents;

internal sealed class GetOrganizationEventsQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetOrganizationEventsQuery, IReadOnlyList<EventResponse>>
{
    public async Task<Result<IReadOnlyList<EventResponse>>> Handle(GetOrganizationEventsQuery request, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        const string sql =
            $"""
             SELECT
                 e.id AS {nameof(EventResponse.Id)},
                 e.category_id AS {nameof(EventResponse.CategoryId)},
                 e.title AS {nameof(EventResponse.Title)},
                 e.description AS {nameof(EventResponse.Description)},
                 e.location AS {nameof(EventResponse.Location)},
                 e.start_at_utc AS {nameof(EventResponse.StartAtUtc)},
                 e.end_at_utc AS {nameof(EventResponse.EndAtUtc)},
                 CASE e.status WHEN 1 THEN 'Published' WHEN 2 THEN 'Completed' WHEN 3 THEN 'Canceled' WHEN 4 THEN 'TakenDown' ELSE 'Draft' END AS {nameof(EventResponse.Status)},
                 (
                     SELECT CASE ei.kind WHEN 2 THEN 'https://i.ytimg.com/vi/' || ei.external_id || '/hqdefault.jpg' ELSE ei.image_url END
                     FROM events.event_images ei
                     WHERE ei.event_id = e.id AND ei.kind IN (0, 2)
                     ORDER BY ei.is_cover DESC, ei.display_order
                     LIMIT 1
                 ) AS {nameof(EventResponse.CoverImageUrl)},
                 e.accent_color AS {nameof(EventResponse.AccentColor)}
             FROM events.events e
             WHERE e.organization_id = @OrganizationId
             ORDER BY e.start_at_utc DESC
             LIMIT 500
             """;

        IEnumerable<EventResponse> rows = await connection.QueryAsync<EventResponse>(
            new CommandDefinition(sql, request, cancellationToken: cancellationToken));

        return rows.AsList();
    }
}
