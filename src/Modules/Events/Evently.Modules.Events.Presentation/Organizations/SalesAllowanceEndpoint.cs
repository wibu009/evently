using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Organizations.GetSalesAllowance;
using Evently.Modules.Events.Application.Organizations.RequestVerification;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Organizations;

internal sealed class SalesAllowanceEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("organizations/{id:guid}/sales-allowance", async (Guid id, Guid? eventId, string? currency, ICurrentActor actor, ISender sender) =>
            {
                Result<SalesAllowanceResponse> result = await sender.Send(new GetSalesAllowanceQuery(actor.Id, id, eventId, currency));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Get Sales Allowance")
            .WithSummary("The organization's plan: what it may still put on sale, and how the limits grow");

        app.MapPost("organizations/{id:guid}/verification-request", async (Guid id, Request? request, ICurrentActor actor, ISender sender) =>
            {
                Result result = await sender.Send(new RequestVerificationCommand(actor.Id, id, request?.Note));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Request Organization Verification")
            .WithSummary("Asks Evently staff to verify the organization (owners)");
    }

    internal sealed record Request(string? Note);
}
