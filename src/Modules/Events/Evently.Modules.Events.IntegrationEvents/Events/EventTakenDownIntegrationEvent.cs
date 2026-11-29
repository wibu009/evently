using Evently.Common.Application.EventBus;

namespace Evently.Modules.Events.IntegrationEvents.Events;

public sealed class EventTakenDownIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid eventId,
    string? publicNotice) : IntegrationEvent(id, occurredOnUtc)
{
    public Guid EventId { get; init; } = eventId;

    public string? PublicNotice { get; init; } = publicNotice;
}
