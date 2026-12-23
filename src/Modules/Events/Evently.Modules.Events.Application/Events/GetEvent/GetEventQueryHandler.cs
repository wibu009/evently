using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Abstractions.Events;
using Evently.Modules.Events.Domain.Events;

namespace Evently.Modules.Events.Application.Events.GetEvent;

internal sealed class GetEventQueryHandler(
    IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetEventQuery, EventResponse>
{
    // Built once from constants: nothing in it can come from a request.
    private static readonly string Sql =
        $"""
         SELECT
             e.id AS {nameof(EventResponse.Id)},
             e.organization_id AS {nameof(EventResponse.OrganizationId)},
             o.name AS {nameof(EventResponse.OrganizerName)},
             o.slug AS {nameof(EventResponse.OrganizerSlug)},
             e.category_id AS {nameof(EventResponse.CategoryId)},
             e.title AS {nameof(EventResponse.Title)},
             e.description AS {nameof(EventResponse.Description)},
             e.location AS {nameof(EventResponse.Location)},
             e.start_at_utc AS {nameof(EventResponse.StartAtUtc)},
             e.end_at_utc AS {nameof(EventResponse.EndAtUtc)},
             CASE e.status
                 WHEN 0 THEN 'Draft'
                 WHEN 1 THEN 'Published'
                 WHEN 2 THEN 'Completed'
                 WHEN 3 THEN 'Canceled'
                 ELSE 'TakenDown'
             END AS {nameof(EventResponse.Status)},
             e.hero_banner_url AS {nameof(EventResponse.HeroBannerUrl)},
             e.accent_color AS {nameof(EventResponse.AccentColor)},
             {DesignSql.LayoutCase("e")} AS {nameof(EventResponse.Layout)},
             {DesignSql.TypefaceCase("e")} AS {nameof(EventResponse.Typeface)},
             {DesignSql.TextureCase("e")} AS {nameof(EventResponse.Texture)},
             e.background_color AS {nameof(EventResponse.BackgroundColor)},
             e.foreground_color AS {nameof(EventResponse.ForegroundColor)},
             e.tagline AS {nameof(EventResponse.Tagline)},
             e.venue_name AS {nameof(EventResponse.VenueName)},
             e.latitude AS {nameof(EventResponse.Latitude)},
             e.longitude AS {nameof(EventResponse.Longitude)},
             e.venue_map_url AS {nameof(EventResponse.VenueMapUrl)},
             {DesignSql.SurfaceStyleCase("e")} AS {nameof(EventResponse.SurfaceStyle)},
             {DesignSql.CornerStyleCase("e")} AS {nameof(EventResponse.CornerStyle)},
             {DesignSql.OrnamentStyleCase("e")} AS {nameof(EventResponse.OrnamentStyle)},
             {DesignSql.HeadlineStyleCase("e")} AS {nameof(EventResponse.HeadlineStyle)},
             e.dark_accent_color AS {nameof(EventResponse.DarkAccentColor)},
             e.dark_background_color AS {nameof(EventResponse.DarkBackgroundColor)},
             e.dark_foreground_color AS {nameof(EventResponse.DarkForegroundColor)},
             e.currency AS {nameof(EventResponse.Currency)},
             CASE e.refund_policy
                 WHEN 0 THEN 'None'
                 WHEN 1 THEN 'OnRequest'
                 WHEN 2 THEN 'ThirtyDays'
                 WHEN 3 THEN 'SevenDays'
                 ELSE 'OneDay'
             END AS {nameof(EventResponse.RefundPolicy)},
             e.id AS PageId,
             e.takedown_public_notice AS TakedownNotice,
             e.content_blocks::text AS ContentBlocksJson,
             tt.id AS {nameof(TicketTypeResponse.TicketTypeId)},
             tt.name AS {nameof(TicketTypeResponse.Name)},
             tt.price AS {nameof(TicketTypeResponse.Price)},
             tt.currency AS {nameof(TicketTypeResponse.Currency)},
             tt.quantity AS {nameof(TicketTypeResponse.Quantity)},
             tt.color AS {nameof(TicketTypeResponse.Color)},
             tt.background_image_url AS {nameof(TicketTypeResponse.BackgroundImageUrl)},
             tt.description AS {nameof(TicketTypeResponse.Description)},
             tt.zone AS {nameof(TicketTypeResponse.Zone)},
             tt.compare_at_price AS {nameof(TicketTypeResponse.CompareAtPrice)},
             tt.max_per_order AS {nameof(TicketTypeResponse.MaxPerOrder)},
             tt.perks::text AS PerksJson
         FROM events.events e
         JOIN events.organizations o ON o.id = e.organization_id
         LEFT JOIN events.ticket_types tt ON tt.event_id = e.id
         WHERE e.id = @EventId AND (@PublicOnly = FALSE OR e.status <> 0)
         """;

    public async Task<Result<EventResponse>> Handle(GetEventQuery request, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        Dictionary<Guid, EventResponse> eventsDictionary = [];
        string? takedownNotice = null;
        string? contentBlocksJson = null;
        await connection.QueryAsync<EventResponse, PageRow?, TicketTypeResponse?, PerksRow?, EventResponse>(
            Sql,
            (@event, page, ticketType, perks) =>
            {
                takedownNotice ??= page?.TakedownNotice;
                contentBlocksJson ??= page?.ContentBlocksJson;
                if (eventsDictionary.TryGetValue(@event.Id, out EventResponse? existingEvent))
                {
                    @event = existingEvent;
                }
                else
                {
                    eventsDictionary.Add(@event.Id, @event);
                }

                if (ticketType is not null)
                {
                    ticketType.Perks.AddRange(TicketPerkJson.Parse(perks?.PerksJson));
                    @event.TicketTypes.Add(ticketType);
                }

                return @event;
            },
            request,
            splitOn: $"PageId,{nameof(TicketTypeResponse.TicketTypeId)},PerksJson");

        if (!eventsDictionary.TryGetValue(request.EventId, out EventResponse? eventDictionary))
        {
            return Result.Failure<EventResponse>(EventErrors.NotFound(request.EventId));
        }

        if (request.PublicOnly && string.Equals(eventDictionary.Status, "TakenDown", StringComparison.Ordinal))
        {
            return Result.Failure<EventResponse>(EventErrors.TakenDown(takedownNotice));
        }

        eventDictionary.ContentBlocks.AddRange(EventContentBlockJson.Parse(contentBlocksJson, visibleOnly: request.PublicOnly));

        const string imagesSql =
            $"""
             SELECT
                 id AS {nameof(EventImageResponse.ImageId)},
                 image_url AS {nameof(EventImageResponse.ImageUrl)},
                 is_cover AS {nameof(EventImageResponse.IsCover)},
                 display_order AS {nameof(EventImageResponse.DisplayOrder)},
                 CASE kind WHEN 1 THEN 'Video' WHEN 2 THEN 'YouTube' WHEN 3 THEN 'Vimeo' ELSE 'Image' END AS {nameof(EventImageResponse.Kind)},
                 external_id AS {nameof(EventImageResponse.ExternalId)},
                 caption AS {nameof(EventImageResponse.Caption)}
             FROM events.event_images
             WHERE event_id = @EventId
             ORDER BY display_order
             """;

        IEnumerable<EventImageResponse> images = await connection.QueryAsync<EventImageResponse>(
            new CommandDefinition(imagesSql, request, cancellationToken: cancellationToken));

        eventDictionary.Images.AddRange(images);

        return eventDictionary;
    }

    /// <summary>Starts with a column that is never null: Dapper drops a whole row object whose first column is null.</summary>
    private sealed record PageRow(Guid PageId, string? TakedownNotice, string? ContentBlocksJson);

    private sealed record PerksRow(string? PerksJson);
}
