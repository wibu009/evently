using Evently.Common.Application.EventBus;

namespace Evently.Modules.Events.IntegrationEvents.Events;

public sealed class EventUpdatedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid eventId,
    string title,
    string description,
    string location)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid EventId { get; init; } = eventId;

    public string Title { get; init; } = title;

    public string Description { get; init; } = description;

    public string Location { get; init; } = location;
}
