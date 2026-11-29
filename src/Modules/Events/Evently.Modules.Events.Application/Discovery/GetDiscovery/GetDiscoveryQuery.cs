using Evently.Common.Application.Caching;

namespace Evently.Modules.Events.Application.Discovery.GetDiscovery;

/// <summary>
/// The storefront home: curated rails instead of a paged grid. Cached briefly (it is the hottest
/// read of the platform and rankings tolerate a minute of staleness).
/// </summary>
/// <param name="UtcOffsetMinutes">Viewer's offset from UTC, so "this weekend" means their weekend.</param>
public sealed record GetDiscoveryQuery(int UtcOffsetMinutes = 0) : ICacheQuery<DiscoveryResponse>
{
    public string CacheKey => $"discovery:v1:{Math.Clamp(UtcOffsetMinutes, -840, 840)}";

    public TimeSpan? Expiration => TimeSpan.FromSeconds(60);

    public TimeSpan? LocalCacheExpiration => TimeSpan.FromSeconds(15);
}

public sealed record DiscoveryResponse(IReadOnlyList<DiscoveryRail> Rails);

/// <param name="Key">hot, new, weekend, deals, selling-fast, soon.</param>
public sealed record DiscoveryRail(string Key, string Title, string Subtitle, IReadOnlyList<EventCardResponse> Events);
