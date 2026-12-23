using System.Data.Common;
using Dapper;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;

namespace Evently.Modules.Events.Application.Discovery.GetDiscovery;

internal sealed class GetDiscoveryQueryHandler(IDbConnectionFactory dbConnectionFactory, IDateTimeProvider dateTimeProvider)
    : IQueryHandler<GetDiscoveryQuery, DiscoveryResponse>
{
    private const int RailSize = 12;

    public async Task<Result<DiscoveryResponse>> Handle(GetDiscoveryQuery request, CancellationToken cancellationToken)
    {
        (DateTime weekendFrom, DateTime weekendTo) = DiscoveryCalendar.Weekend(dateTimeProvider.UtcNow, Math.Clamp(request.UtcOffsetMinutes, -840, 840));

        // One round trip: every rail is a slice of the same card set.
        const string sql =
            $"""
             WITH cards AS (SELECT {EventCardSql.Columns} {EventCardSql.From})
             SELECT 'hot' AS Rail, * FROM (SELECT * FROM cards WHERE TicketsSoldThisWeek > 0 ORDER BY TicketsSoldThisWeek DESC, StartAtUtc LIMIT @RailSize) hot
             UNION ALL
             SELECT 'new', * FROM (SELECT * FROM cards ORDER BY PublishedAtUtc DESC NULLS LAST, Id DESC LIMIT @RailSize) fresh
             UNION ALL
             SELECT 'weekend', * FROM (SELECT * FROM cards WHERE StartAtUtc >= @WeekendFrom AND StartAtUtc < @WeekendTo ORDER BY StartAtUtc LIMIT @RailSize) weekend
             UNION ALL
             SELECT 'deals', * FROM (SELECT * FROM cards WHERE CompareAtPrice IS NOT NULL ORDER BY (CompareAtPrice - FromPrice) / NULLIF(CompareAtPrice, 0) DESC LIMIT @RailSize) deals
             UNION ALL
             SELECT 'selling-fast', * FROM (SELECT * FROM cards WHERE Capacity > 0 AND TicketsSold < Capacity AND TicketsSold / Capacity >= 0.7 ORDER BY TicketsSold / Capacity DESC LIMIT @RailSize) fast
             UNION ALL
             SELECT 'soon', * FROM (SELECT * FROM cards ORDER BY StartAtUtc, Id LIMIT @RailSize) soon
             """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        IEnumerable<(string Rail, EventCardResponse Card)> rows = await connection.QueryAsync<RailRow, EventCardResponse, (string, EventCardResponse)>(
            new CommandDefinition(sql, new { WeekendFrom = weekendFrom, WeekendTo = weekendTo, RailSize }, cancellationToken: cancellationToken),
            (rail, card) => (rail.Rail, card),
            splitOn: nameof(EventCardResponse.Id));

        ILookup<string, EventCardResponse> byRail = rows.ToLookup(r => r.Rail, r => r.Card);

        DiscoveryRail[] rails =
        [
            new("hot", "Hot right now", "Selling the most tickets this week", [.. byRail["hot"]]),
            new("selling-fast", "Going fast", "Over 70% sold — don't wait", [.. byRail["selling-fast"]]),
            new("weekend", "This weekend", "Friday night to Sunday", [.. byRail["weekend"]]),
            new("deals", "On sale", "Tiers below their usual price", [.. byRail["deals"]]),
            new("new", "Just announced", "Freshly published", [.. byRail["new"]]),
            new("soon", "Coming up", "The next shows on the calendar", [.. byRail["soon"]])
        ];

        return new DiscoveryResponse([.. rails.Where(r => r.Events.Count > 0)]);
    }

    private sealed record RailRow(string Rail);
}
