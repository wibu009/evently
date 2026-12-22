using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Events.GetEvents;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Events;

internal sealed class GetEventsEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("console/events", async (ISender sender, int page = 1, int pageSize = 10) =>
            {
                Result<GetEventsResponse> result = await sender.Send(new GetEventsQuery(page, pageSize));
                return result.Match(Results.Ok, ApiResults.Problem);
            })
            // Every organization's events, drafts included: platform staff only.
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .WithTags(Tags.Events)
            .WithName("Get Events")
            .Produces<GetEventsResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithSummary("Lists every event on the platform (platform staff)")
            .WithDescription("Fetches the events ordered by their start date. Returns a paged result with the total count.");
    }
}
