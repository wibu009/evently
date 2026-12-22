using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Organizations.Application.Organizations.CancelOwnerExit;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Organizations.Presentation.Organizations;

/// <summary>No recent sign-in needed: it only keeps things as they are, and the owner under attack has to be quick.</summary>
internal sealed class CancelOwnerExitEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("organizations/{id:guid}/members/{memberId:guid}/owner-exit", async (Guid id, Guid memberId, ICurrentActor actor, ISender sender) =>
            {
                Result result = await sender.Send(new CancelOwnerExitCommand(actor.Id, id, memberId));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Cancel Owner Exit")
            .WithSummary("Stops the scheduled removal or demotion of an owner (owners)");
    }
}
