using Evently.Common.Domain;

namespace Evently.Modules.Events.Domain.Events;

public sealed class EventPublishedDomainEvent(Guid eventId, bool salesHeldForReview = false) : DomainEvent
{
    public Guid EventId { get; init; } = eventId;

    /// <summary>Screening flagged the listing: it is visible, but tickets can't be bought until staff clear it.</summary>
    public bool SalesHeldForReview { get; init; } = salesHeldForReview;
}
