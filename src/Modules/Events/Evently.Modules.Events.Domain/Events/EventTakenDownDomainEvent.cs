using Evently.Common.Domain;

namespace Evently.Modules.Events.Domain.Events;

public sealed class EventTakenDownDomainEvent(Guid eventId, string? publicNotice) : DomainEvent
{
    public Guid EventId { get; init; } = eventId;

    public string? PublicNotice { get; init; } = publicNotice;
}
