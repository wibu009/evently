using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Events.UpdateEventVenue;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Events;

internal sealed class UpdateEventVenueEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("events/{id:guid}/venue", async (Guid id, Request request, ICurrentActor actor, ISender sender) =>
            {
                Result result = await sender.Send(new UpdateEventVenueCommand(
                    actor.Id,
                    id,
                    request.VenueName,
                    request.Latitude,
                    request.Longitude,
                    request.VenueMapUrl));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Events)
            .WithName("Update Event Venue")
            .WithSummary("Venue name, map pin and the organizer's venue map image");
    }

#pragma warning disable CA1054, CA1056
    internal sealed record Request(string? VenueName, double? Latitude, double? Longitude, string? VenueMapUrl);
#pragma warning restore CA1054, CA1056
}
