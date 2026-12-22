using Evently.Common.Application.EventBus;

namespace Evently.Modules.Events.IntegrationEvents.Events;

public sealed class EventTakenDownIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid eventId,
    string? publicNotice,
    bool suspendOrganization = false,
    bool blacklistIdentities = false,
    Guid? moderatorId = null,
    string? reasonCode = null) : IntegrationEvent(id, occurredOnUtc)
{
    public Guid EventId { get; init; } = eventId;

    public string? PublicNotice { get; init; } = publicNotice;

    public bool SuspendOrganization { get; init; } = suspendOrganization;

    public bool BlacklistIdentities { get; init; } = blacklistIdentities;

    public Guid? ModeratorId { get; init; } = moderatorId;

    public string? ReasonCode { get; init; } = reasonCode;
}
