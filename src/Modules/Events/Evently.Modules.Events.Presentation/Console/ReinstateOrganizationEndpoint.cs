using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Console.ChangeOrganizationStatus;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Console;

internal sealed class ReinstateOrganizationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("console/organizations/{id:guid}/reinstate", async (Guid id, Request? request, ICurrentActor actor, ISender sender) =>
            {
                Result result = await sender.Send(
                    new ChangeOrganizationStatusCommand(actor.Id, id, OrganizationStatusAction.Reinstate, request?.Reason));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .WithTags(Tags.Console)
            .WithName("Reinstate Organization")
            .WithSummary("Lifts a suspension (back to unverified)");
    }

    internal sealed record Request(string? Reason);
}
