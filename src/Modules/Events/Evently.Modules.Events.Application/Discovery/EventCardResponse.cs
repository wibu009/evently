#pragma warning disable CA1054, CA1056 // Image URLs are transported as validated strings by design.

namespace Evently.Modules.Events.Application.Discovery;

/// <summary>What a storefront card needs, in one row: no follow-up requests per card.</summary>
public sealed record EventCardResponse(
    Guid Id,
    string Title,
    string? Tagline,
    DateTime StartAtUtc,
    DateTime? EndAtUtc,
    string Venue,
    string? CoverUrl,
    string? AccentColor,
    string CategoryName,
    string OrganizerName,
    string OrganizerSlug,
    bool OrganizerVerified,
    decimal? FromPrice,
    string? Currency,
    decimal? CompareAtPrice,
    decimal? Capacity,
    decimal TicketsSold,
    decimal TicketsSoldThisWeek,
    DateTime? PublishedAtUtc)
{
    public bool SoldOut => Capacity is > 0 && TicketsSold >= Capacity;

    public bool SellingFast => Capacity is > 0 && !SoldOut && TicketsSold / Capacity.Value >= 0.7m;
}

internal static class EventCardSql
{
    internal const string Columns = """
            e.id AS Id,
            e.title AS Title,
            e.tagline AS Tagline,
            e.start_at_utc AS StartAtUtc,
            e.end_at_utc AS EndAtUtc,
            COALESCE(e.venue_name, e.location) AS Venue,
            COALESCE(e.hero_banner_url,
                (SELECT i.image_url FROM events.event_images i WHERE i.event_id = e.id AND i.kind = 0
                 ORDER BY i.is_cover DESC, i.display_order LIMIT 1)) AS CoverUrl,
            e.accent_color AS AccentColor,
            c.name AS CategoryName,
            o.name AS OrganizerName,
            o.slug AS OrganizerSlug,
            (o.status = 1) AS OrganizerVerified,
            p.from_price AS FromPrice,
            p.currency AS Currency,
            p.best_compare_at AS CompareAtPrice,
            p.capacity AS Capacity,
            COALESCE(sales.total, 0) AS TicketsSold,
            COALESCE(sales.recent, 0) AS TicketsSoldThisWeek,
            e.published_at_utc AS PublishedAtUtc
        """;

    internal const string From = """
        FROM events.events e
        JOIN events.organizations o ON o.id = e.organization_id
        JOIN events.categories c ON c.id = e.category_id
        LEFT JOIN LATERAL (
            SELECT MIN(tt.price) AS from_price, MIN(tt.currency) AS currency, SUM(tt.quantity) AS capacity,
                   -- The struck-through price must belong to the tier the card advertises ("from" = the cheapest),
                   -- otherwise a full-price tier is shown as discounted against another tier's old price.
                   (array_agg(tt.compare_at_price ORDER BY tt.price, tt.compare_at_price DESC NULLS LAST))[1] AS best_compare_at
            FROM events.ticket_types tt WHERE tt.event_id = e.id) p ON TRUE
        LEFT JOIN LATERAL (
            SELECT SUM(s.tickets) AS total, SUM(s.tickets) FILTER (WHERE s.day >= current_date - 7) AS recent
            FROM events.event_sales_days s WHERE s.event_id = e.id) sales ON TRUE
        WHERE e.status = 1 AND COALESCE(e.end_at_utc, e.start_at_utc) > now() AND o.status <> 2
        """;
}
