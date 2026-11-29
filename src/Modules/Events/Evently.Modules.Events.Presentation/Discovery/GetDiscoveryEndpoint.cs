using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Discovery.GetDiscovery;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Discovery;

internal sealed class GetDiscoveryEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("discover", async (ISender sender, int tzOffset = 0) =>
            {
                Result<DiscoveryResponse> result = await sender.Send(new GetDiscoveryQuery(tzOffset));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .AllowAnonymous()
            .WithTags(Tags.Discovery)
            .WithName("Discover")
            .WithSummary("Storefront rails: hot, going fast, this weekend, on sale, just announced, coming up");
    }
}
