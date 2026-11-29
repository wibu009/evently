using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain.Organizations;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Organizations.ChangeMemberRole;
using Evently.Modules.Events.Domain.Organizations;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Organizations;

internal sealed class ChangeMemberRoleEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("organizations/{id:guid}/members/{memberId:guid}", async (Guid id, Guid memberId, Request request, ICurrentActor actor, ISender sender) =>
            {
                if (!Enum.TryParse(request.Role, ignoreCase: true, out OrganizationRole role))
                {
                    return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Organizations.InvalidRole", detail: "Unknown role");
                }

                Result result = await sender.Send(new ChangeMemberRoleCommand(actor.Id, id, memberId, role));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Change Organization Member Role")
            .WithSummary("Changes a member's role; the last owner cannot be demoted (owners)");
    }

    internal sealed record Request(string Role);
}
