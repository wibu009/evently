using Evently.Common.Domain;

namespace Evently.Modules.Attendance.Domain.Tickets;

public sealed class TicketVoidedDomainEvent(Guid ticketId, Guid eventId) : DomainEvent
{
    public Guid TicketId { get; init; } = ticketId;

    public Guid EventId { get; init; } = eventId;
}
