using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Organizations.Application.Organizations.CreateOrganization;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Organizations.Presentation.Organizations;

internal sealed class CreateOrganizationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("organizations", async (Request request, ICurrentActor actor, ISender sender) =>
            {
                if (actor.VerifiedEmail is null)
                {
                    return Results.Problem(
                        statusCode: StatusCodes.Status403Forbidden,
                        title: "Organizations.EmailNotVerified",
                        detail: "Verify your email before opening an organization.");
                }

                Result<Guid> result = await sender.Send(
                    new CreateOrganizationCommand(actor.Id, actor.VerifiedEmail, request.Name, request.Slug));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Create Organization")
            .WithSummary("Creates an organization with the caller as Owner");
    }

    internal sealed record Request(string Name, string Slug);
}
