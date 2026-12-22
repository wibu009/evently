using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Abstractions.Events;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Discovery.GetOrganizer;

internal sealed class GetOrganizerQueryHandler(IDbConnectionFactory dbConnectionFactory) : IQueryHandler<GetOrganizerQuery, OrganizerResponse>
{
    public async Task<Result<OrganizerResponse>> Handle(GetOrganizerQuery request, CancellationToken cancellationToken)
    {
        string sql =
            $"""
            SELECT o.id AS {nameof(OrganizerResponse.Id)},
                   o.name AS {nameof(OrganizerResponse.Name)},
                   o.slug AS {nameof(OrganizerResponse.Slug)},
                   o.description AS {nameof(OrganizerResponse.Description)},
                   (o.status = 1) AS {nameof(OrganizerResponse.Verified)},
                   (SELECT COUNT(*) FROM events.events e WHERE e.organization_id = o.id AND e.status = 1
                      AND COALESCE(e.end_at_utc, e.start_at_utc) > now())::int AS {nameof(OrganizerResponse.UpcomingEvents)},
                   COALESCE((SELECT SUM(s.tickets) FROM events.event_sales_days s JOIN events.events e ON e.id = s.event_id
                      WHERE e.organization_id = o.id), 0) AS {nameof(OrganizerResponse.TicketsSold)},
                   {DesignSql.LayoutCase("o")} AS {nameof(OrganizerResponse.Layout)},
                   {DesignSql.TypefaceCase("o")} AS {nameof(OrganizerResponse.Typeface)},
                   {DesignSql.TextureCase("o")} AS {nameof(OrganizerResponse.Texture)},
                   {DesignSql.SurfaceStyleCase("o")} AS {nameof(OrganizerResponse.SurfaceStyle)},
                   {DesignSql.CornerStyleCase("o")} AS {nameof(OrganizerResponse.CornerStyle)},
                   {DesignSql.OrnamentStyleCase("o")} AS {nameof(OrganizerResponse.OrnamentStyle)},
                   {DesignSql.HeadlineStyleCase("o")} AS {nameof(OrganizerResponse.HeadlineStyle)},
                   {DesignSql.EventListStyleCase("o")} AS {nameof(OrganizerResponse.EventListStyle)},
                   o.accent_color AS {nameof(OrganizerResponse.AccentColor)},
                   o.background_color AS {nameof(OrganizerResponse.BackgroundColor)},
                   o.foreground_color AS {nameof(OrganizerResponse.ForegroundColor)},
                   o.dark_accent_color AS {nameof(OrganizerResponse.DarkAccentColor)},
                   o.dark_background_color AS {nameof(OrganizerResponse.DarkBackgroundColor)},
                   o.dark_foreground_color AS {nameof(OrganizerResponse.DarkForegroundColor)},
                   o.tagline AS {nameof(OrganizerResponse.Tagline)},
                   o.hero_banner_url AS {nameof(OrganizerResponse.HeroBannerUrl)},
                   o.logo_url AS {nameof(OrganizerResponse.LogoUrl)},
                   o.website_url AS {nameof(OrganizerResponse.WebsiteUrl)},
                   o.location AS {nameof(OrganizerResponse.Location)}
            FROM events.organizations o
            WHERE o.slug = @Slug AND o.status <> 2
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        OrganizerResponse? organizer = await connection.QuerySingleOrDefaultAsync<OrganizerResponse>(
            new CommandDefinition(sql, new { Slug = request.Slug.Trim().ToLowerInvariant() }, cancellationToken: cancellationToken));

        return organizer is null ? Result.Failure<OrganizerResponse>(OrganizationErrors.AccessDenied) : organizer;
    }
}
