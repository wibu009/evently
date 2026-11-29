using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Attendance.Application.Attendees.CheckInAttendee;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Attendance.Presentation.Attendees;

internal sealed class CheckInAttendeeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("attendees/check-in", async (
                Request request,
                ICurrentActor actor,
                ISender sender) =>
            {
                Result result = await sender.Send(
                    new CheckInAttendeeCommand(actor.Id, request.EventId, request.TicketId));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Attendees)
            .WithName("Check In Attendee")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithSummary("Checks in an attendee for a ticket")
            .WithDescription("Door staff of the organizing team check a ticket of their event in by hand (guest list).");
    }
    
    private sealed record Request(Guid EventId, Guid TicketId);
}
