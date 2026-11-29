using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Attendance.Application.Abstractions.Data;
using Evently.Modules.Attendance.Domain.Attendees;
using Evently.Modules.Attendance.Domain.Tickets;
using Microsoft.Extensions.Logging;

namespace Evently.Modules.Attendance.Application.Attendees.CheckInAttendee;

internal sealed class CheckInAttendeeCommandHandler(
    IAttendeeRepository attendeeRepository,
    ITicketRepository ticketRepository,
    IUnitOfWork unitOfWork,
    ILogger<CheckInAttendeeCommandHandler> logger)
    : ICommandHandler<CheckInAttendeeCommand>
{
    public async Task<Result> Handle(CheckInAttendeeCommand request, CancellationToken cancellationToken)
    {
        Ticket? ticket = await ticketRepository.GetAsync(request.TicketId, cancellationToken);

        // A ticket of another event looks exactly like a missing one to this door.
        if (ticket is null || ticket.EventId != request.EventId)
        {
            return Result.Failure(TicketErrors.NotFound);
        }

        Attendee? attendee = await attendeeRepository.GetAsync(ticket.AttendeeId, cancellationToken);
        if (attendee is null)
        {
            return Result.Failure(AttendeeErrors.NotFound(ticket.AttendeeId));
        }

        Result result = attendee.CheckIn(ticket);
        
        await unitOfWork.SaveChangesAsync(cancellationToken);
        
        if (result.IsFailure)
        {
            logger.LogWarning(
                "Check in failed: {AttendeeId}, {TicketId}, {@Error}",
                attendee.Id,
                ticket.Id,
                result.Error);
        }

        return result;
    }
}