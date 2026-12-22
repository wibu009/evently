using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Organizations.Application.BlockedIdentities;
using Evently.Modules.Organizations.Domain.BlockedIdentities;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Organizations.Presentation.BlockedIdentities;

internal sealed class GetBlockedIdentitiesEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("console/blocked-identities", async (bool? activeOnly, ISender sender) =>
            {
                Result<IReadOnlyList<BlockedIdentityResponse>> result =
                    await sender.Send(new GetBlockedIdentitiesQuery(activeOnly ?? true));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .WithTags(Tags.Console)
            .WithName("Get Blocked Identities")
            .WithSummary("Lists blocked merchant/organizer identities (Console)");
    }
}

internal sealed class AddBlockedIdentityEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("console/blocked-identities", async (Request request, ICurrentActor actor, ISender sender) =>
            {
                Result<BlockedIdentityResponse> result = await sender.Send(new AddBlockedIdentityCommand(
                    actor.Id,
                    request.Kind,
                    request.RawValue,
                    request.Reason,
                    request.SourceOrganizationId));

                return result.Match(
                    b => Results.Created($"/console/blocked-identities/{b.Id}", b),
                    ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .WithTags(Tags.Console)
            .WithName("Add Blocked Identity")
            .WithSummary("Adds a blocked tax ID, billing email, or owner user ID (Console)");
    }

    internal sealed record Request(
        BlockedIdentityKind Kind,
        string RawValue,
        string Reason,
        Guid? SourceOrganizationId = null);
}

internal sealed class RemoveBlockedIdentityEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("console/blocked-identities/{id:guid}", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result result = await sender.Send(new RemoveBlockedIdentityCommand(actor.Id, id));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .WithTags(Tags.Console)
            .WithName("Remove Blocked Identity")
            .WithSummary("Deactivates a blocked identity entry (Console)");
    }
}
