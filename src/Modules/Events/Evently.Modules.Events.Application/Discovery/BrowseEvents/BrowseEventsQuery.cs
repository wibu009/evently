using Evently.Common.Application.Messaging;

namespace Evently.Modules.Events.Application.Discovery.BrowseEvents;

public enum BrowseSort
{
    /// <summary>Earliest start first.</summary>
    Soonest,

    /// <summary>Most recently published first.</summary>
    Newest
}

/// <summary>
/// Infinite-scroll search with keyset pagination: pass <see cref="BrowseEventsPage.NextCursor"/>
/// back to get the next page. No OFFSET, so pages stay fast and nothing repeats or disappears when
/// events are published meanwhile.
/// </summary>
public sealed record BrowseEventsQuery(
    string? Search,
    Guid? CategoryId,
    string? OrganizerSlug,
    DateTime? FromUtc,
    DateTime? ToUtc,
    bool DealsOnly,
    BrowseSort Sort,
    string? Cursor,
    int Limit = 24) : IQuery<BrowseEventsPage>;

public sealed record BrowseEventsPage(IReadOnlyList<EventCardResponse> Items, string? NextCursor);
