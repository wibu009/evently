using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Discovery.GetOrganizer;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Discovery;

internal sealed class GetOrganizerEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("organizers/{slug}", async (string slug, ISender sender) =>
            {
                Result<OrganizerResponse> result = await sender.Send(new GetOrganizerQuery(slug));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .AllowAnonymous()
            .WithTags(Tags.Discovery)
            .WithName("Get Organizer")
            .WithSummary("Public organizer profile (their events: events/browse?organizer=slug)");
    }
}
