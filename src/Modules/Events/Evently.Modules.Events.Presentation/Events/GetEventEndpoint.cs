using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Events.GetEvent;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Events;

internal sealed class GetEventEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("events/{id:guid}", async (Guid id, HttpContext http, ISender sender) =>
            {
                Result<EventResponse> result = await sender.Send(new GetEventQuery(id, PublicOnly: true));
                if (result.IsFailure && string.Equals(result.Error.Code, "Events.TakenDown", StringComparison.Ordinal))
                {
                    http.Response.Headers["X-Robots-Tag"] = "noindex";
                    return Results.Problem(
                        title: result.Error.Code,
                        detail: result.Error.Description,
                        statusCode: StatusCodes.Status410Gone);
                }

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .AllowAnonymous()
            .WithTags(Tags.Events)
            .WithName("Get Event")
            .Produces<EventResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status410Gone)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithSummary("Retrieves an event by ID")
            .WithDescription("Public read of a published, completed or canceled event — drafts read as 404, taken-down listings return 410. Organizers use GET events/{id}/manage.");
    }
}
