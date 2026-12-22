using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Organizations.Application.Organizations.ChangeOrganizationStatus;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Organizations.Presentation.Organizations;

internal sealed class SuspendOrganizationEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("console/organizations/{id:guid}/suspend", async (Guid id, Request? request, ICurrentActor actor, ISender sender) =>
            {
                Result result = await sender.Send(
                    new ChangeOrganizationStatusCommand(actor.Id, id, OrganizationStatusAction.Suspend, request?.Reason));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .WithTags(Tags.Console)
            .WithName("Suspend Organization")
            .WithSummary("Suspends an organization so its events cannot be published (Evently staff only)");
    }

    internal sealed record Request(string? Reason);
}
