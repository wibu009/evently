using Evently.Common.Domain;

namespace Evently.Modules.Events.Domain.Events;

/// <summary>Staff reviewed a flagged, published listing and released its ticket sales.</summary>
public sealed class EventReviewClearedDomainEvent(Guid eventId) : DomainEvent
{
    public Guid EventId { get; init; } = eventId;
}
