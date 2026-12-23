using Evently.Common.Application.EventBus;

namespace Evently.Modules.Attendance.IntegrationEvents.Tickets;

/// <summary>A ticket was used at the door.</summary>
public sealed class TicketCheckedInIntegrationEvent(Guid id, DateTime occurredOnUtc, Guid ticketId, Guid eventId, DateTime usedAtUtc)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid TicketId { get; init; } = ticketId;

    public Guid EventId { get; init; } = eventId;

    public DateTime UsedAtUtc { get; init; } = usedAtUtc;
}
