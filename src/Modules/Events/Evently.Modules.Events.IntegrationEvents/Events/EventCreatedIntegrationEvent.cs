using Evently.Common.Application.EventBus;

namespace Evently.Modules.Events.IntegrationEvents.Events;

public sealed class EventCreatedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid eventId,
    Guid organizationId,
    DateTime startAtUtc,
    DateTime? endAtUtc)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid EventId { get; init; } = eventId;

    public Guid OrganizationId { get; init; } = organizationId;

    public DateTime StartAtUtc { get; init; } = startAtUtc;

    public DateTime? EndAtUtc { get; init; } = endAtUtc;
}
