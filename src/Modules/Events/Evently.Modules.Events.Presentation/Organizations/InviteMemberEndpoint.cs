using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain.Organizations;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Organizations.InviteMember;
using Evently.Modules.Events.Domain.Organizations;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Organizations;

internal sealed class InviteMemberEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("organizations/{id:guid}/members", async (Guid id, Request request, ICurrentActor actor, ISender sender) =>
            {
                if (!Enum.TryParse(request.Role, ignoreCase: true, out OrganizationRole role))
                {
                    return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Organizations.InvalidRole", detail: "Unknown role");
                }

                Result<Guid> result = await sender.Send(new InviteMemberCommand(actor.Id, id, request.Email, role));

                return result.Match(memberId => Results.Ok(new { memberId }), ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Invite Organization Member")
            .WithSummary("Invites someone by email with a role (owners)");
    }

    internal sealed record Request(string Email, string Role);
}
