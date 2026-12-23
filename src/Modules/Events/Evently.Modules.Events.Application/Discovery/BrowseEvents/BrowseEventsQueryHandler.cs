using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Application.Pagination;
using Evently.Common.Domain;

namespace Evently.Modules.Events.Application.Discovery.BrowseEvents;

internal sealed class BrowseEventsQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<BrowseEventsQuery, BrowseEventsPage>
{
    private const string FilteredSql =
        $"""
         SELECT {EventCardSql.Columns}
         {EventCardSql.From}
           AND (@Search::text IS NULL OR e.title ILIKE @Search OR e.description ILIKE @Search OR e.location ILIKE @Search OR e.venue_name ILIKE @Search)
           AND (@CategoryId::uuid IS NULL OR e.category_id = @CategoryId)
           AND (@OrganizerSlug::text IS NULL OR o.slug = @OrganizerSlug)
           AND (@FromUtc::timestamptz IS NULL OR e.start_at_utc >= @FromUtc)
           AND (@ToUtc::timestamptz IS NULL OR e.start_at_utc < @ToUtc)
           AND (@DealsOnly = FALSE OR p.best_compare_at IS NOT NULL)
         """;

    private const string NewestFirstSql =
        $"""
         {FilteredSql}
           AND (@CursorAt::timestamptz IS NULL OR (COALESCE(e.published_at_utc, e.start_at_utc), e.id) < (@CursorAt, @CursorId))
         ORDER BY COALESCE(e.published_at_utc, e.start_at_utc) DESC, e.id DESC
         LIMIT @Take
         """;

    private const string SoonestFirstSql =
        $"""
         {FilteredSql}
           AND (@CursorAt::timestamptz IS NULL OR (e.start_at_utc, e.id) > (@CursorAt, @CursorId))
         ORDER BY e.start_at_utc, e.id
         LIMIT @Take
         """;

    public async Task<Result<BrowseEventsPage>> Handle(BrowseEventsQuery request, CancellationToken cancellationToken)
    {
        int limit = Math.Clamp(request.Limit, 1, 60);
        var cursor = KeysetCursor.Decode(request.Cursor);
        bool newest = request.Sort == BrowseSort.Newest;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        List<EventCardResponse> rows = (await connection.QueryAsync<EventCardResponse>(new CommandDefinition(
            newest ? NewestFirstSql : SoonestFirstSql,
            new
            {
                Search = string.IsNullOrWhiteSpace(request.Search) ? null : $"%{request.Search.Trim()}%",
                request.CategoryId,
                OrganizerSlug = string.IsNullOrWhiteSpace(request.OrganizerSlug) ? null : request.OrganizerSlug.Trim().ToLowerInvariant(),
                request.FromUtc,
                request.ToUtc,
                request.DealsOnly,
                CursorAt = cursor?.At,
                CursorId = cursor?.Id,
                Take = limit + 1
            },
            cancellationToken: cancellationToken))).AsList();

        string? next = null;
        if (rows.Count > limit)
        {
            EventCardResponse last = rows[limit - 1];
            next = KeysetCursor.Encode(newest ? last.PublishedAtUtc ?? last.StartAtUtc : last.StartAtUtc, last.Id);
        }

        return new BrowseEventsPage([.. rows.Take(limit)], next);
    }
}
