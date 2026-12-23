using Evently.Common.Domain;
using Evently.Modules.Attendance.Domain.Attendees;
using Evently.Modules.Attendance.Domain.Events;

namespace Evently.Modules.Attendance.Domain.Tickets;

public sealed class Ticket : Entity
{
    private Ticket() { }
    
    public Guid Id { get; private set; }
    public Guid AttendeeId { get; private set; }
    public Guid EventId { get; private set; }
    public string Code { get; private set; }
    public DateTime? UsedAtUtc { get; private set; }

    /// <summary>When the ticket was given back; since then it opens no door.</summary>
    public DateTime? VoidedAtUtc { get; private set; }
    
    public static Ticket Create(Guid ticketId, Attendee attendee, Event @event, string code)
    {
        var ticket = new Ticket
        {
            Id = ticketId,
            AttendeeId = attendee.Id,
            EventId = @event.Id,
            Code = code
        };

        ticket.RaiseDomainEvent(new TicketCreatedDomainEvent(ticket.Id, ticket.EventId));

        return ticket;
    }
    
    public void Void(DateTime utcNow)
    {
        if (VoidedAtUtc is not null)
        {
            return;
        }

        VoidedAtUtc = utcNow;
        RaiseDomainEvent(new TicketVoidedDomainEvent(Id, EventId));
    }

    internal void MarkAsUsed()
    {
        UsedAtUtc = DateTime.UtcNow;

        RaiseDomainEvent(new TicketUsedDomainEvent(Id));
    }

    /// <summary>
    /// Hands the ticket over to another attendee after a ticket transfer.
    /// Tickets that were already used cannot change owners.
    /// </summary>
    public Result TransferTo(Guid attendeeId, string code)
    {
        if (UsedAtUtc.HasValue)
        {
            return Result.Failure(TicketErrors.CannotTransferUsedTicket);
        }

        AttendeeId = attendeeId;

        // The code rotates on transfer; the old one must no longer admit anyone.
        Code = code;

        return Result.Success();
    }
}
