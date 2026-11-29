using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Attendance.Application.Abstractions.Organizations;

namespace Evently.Modules.Attendance.Application.Attendees.CheckInTicketByCode;

/// <param name="ActorId">The door staff member scanning.</param>
/// <param name="EventId">The event this door belongs to: a valid ticket for another event is refused.</param>
/// <param name="TicketCode">The scanned QR payload.</param>
public sealed record CheckInTicketByCodeCommand(Guid ActorId, Guid EventId, string TicketCode)
    : ICommand<CheckInTicketByCodeResponse>, IEventScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.CheckIn;
}
