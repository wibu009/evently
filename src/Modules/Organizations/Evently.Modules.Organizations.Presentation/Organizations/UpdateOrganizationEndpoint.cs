using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Organizations.Application.Organizations.UpdateOrganization;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Organizations.Presentation.Organizations;

internal sealed class UpdateOrganizationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("organizations/{id:guid}", async (Guid id, Request request, ICurrentActor actor, ISender sender) =>
            {
                Result result = await sender.Send(
                    new UpdateOrganizationCommand(actor.Id, id, request.Name, request.Description));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Update Organization")
            .WithSummary("Updates organization name and description (owners)");
    }

    internal sealed record Request(string Name, string? Description);
}
