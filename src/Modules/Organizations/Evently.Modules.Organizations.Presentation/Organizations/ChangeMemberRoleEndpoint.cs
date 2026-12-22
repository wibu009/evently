using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Organizations.Application.Organizations;
using Evently.Modules.Organizations.Application.Organizations.ChangeMemberRole;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Organizations.Presentation.Organizations;

internal sealed class ChangeMemberRoleEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("organizations/{id:guid}/members/{memberId:guid}", async (Guid id, Guid memberId, Request request, ICurrentActor actor, ISender sender) =>
            {
                if (!Enum.TryParse(request.Role, ignoreCase: true, out OrganizationRole role) ||
                    !Enum.IsDefined(role) ||
                    int.TryParse(request.Role, out _))
                {
                    return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Organizations.InvalidRole", detail: "Unknown role");
                }

                Result<MemberChangeResponse> result = await sender.Send(new ChangeMemberRoleCommand(actor.Id, id, memberId, role));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .WithTags(Tags.Organizations)
            .WithName("Change Organization Member Role")
            .WithSummary("Changes a team member's role in the organization (owners)");
    }

    internal sealed record Request(string Role);
}
