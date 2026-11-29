using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Attendance.Application.Abstractions.Organizations;

namespace Evently.Modules.Attendance.Application.Attendees.CheckInAttendee;

/// <summary>Manual check-in from the guest list (door staff picks the ticket instead of scanning it).</summary>
public sealed record CheckInAttendeeCommand(Guid ActorId, Guid EventId, Guid TicketId) : ICommand, IEventScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.CheckIn;
}
