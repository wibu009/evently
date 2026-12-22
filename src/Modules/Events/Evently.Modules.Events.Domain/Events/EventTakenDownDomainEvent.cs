using Evently.Common.Domain;

namespace Evently.Modules.Events.Domain.Events;

public sealed class EventTakenDownDomainEvent(
    Guid eventId,
    string? publicNotice,
    bool suspendOrganization = false,
    bool blacklistIdentities = false,
    Guid? moderatorId = null,
    string? reasonCode = null) : DomainEvent
{
    public Guid EventId { get; init; } = eventId;

    public string? PublicNotice { get; init; } = publicNotice;

    public bool SuspendOrganization { get; init; } = suspendOrganization;

    public bool BlacklistIdentities { get; init; } = blacklistIdentities;

    public Guid? ModeratorId { get; init; } = moderatorId;

    public string? ReasonCode { get; init; } = reasonCode;
}
