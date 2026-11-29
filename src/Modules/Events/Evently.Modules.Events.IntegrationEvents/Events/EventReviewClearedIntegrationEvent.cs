using Evently.Common.Application.EventBus;

namespace Evently.Modules.Events.IntegrationEvents.Events;

/// <summary>A listing held for review was cleared by Evently staff: its tickets may now be sold.</summary>
public sealed class EventReviewClearedIntegrationEvent(Guid id, DateTime occurredOnUtc, Guid eventId)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid EventId { get; init; } = eventId;
}
