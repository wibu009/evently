using Evently.Common.Application.Caching;

namespace Evently.Modules.Ticketing.Application.Events.GetAvailability;

/// <summary>
/// Live stock per tier, read from the same rows checkout locks, so the storefront never shows
/// numbers the cart would contradict. Cached for a few seconds to absorb on-sale spikes.
/// </summary>
public sealed record GetEventAvailabilityQuery(Guid EventId) : ICacheQuery<EventAvailabilityResponse>
{
    public string CacheKey => $"availability:{EventId:N}";

    public TimeSpan? Expiration => TimeSpan.FromSeconds(5);

    public TimeSpan? LocalCacheExpiration => TimeSpan.FromSeconds(2);
}

public sealed record EventAvailabilityResponse(Guid EventId, bool OnSale, IReadOnlyList<TierAvailabilityResponse> Tiers);

public sealed record TierAvailabilityResponse(Guid TicketTypeId, decimal Capacity, decimal Available);
