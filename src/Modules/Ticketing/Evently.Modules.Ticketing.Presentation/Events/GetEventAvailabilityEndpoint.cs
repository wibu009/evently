using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Ticketing.Application.Events.GetAvailability;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Ticketing.Presentation.Events;

internal sealed class GetEventAvailabilityEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("events/{id:guid}/availability", async (Guid id, ISender sender) =>
            {
                Result<EventAvailabilityResponse> result = await sender.Send(new GetEventAvailabilityQuery(id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .AllowAnonymous()
            .WithTags("Events")
            .WithName("Get Event Availability")
            .WithSummary("Tickets left per tier (live stock, cached a few seconds)");
    }
}
