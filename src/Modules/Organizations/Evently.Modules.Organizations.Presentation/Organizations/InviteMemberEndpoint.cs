using Microsoft.AspNetCore.RateLimiting;
using Evently.Common.Security;
using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Organizations.Application.Organizations.InviteMember;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Organizations.Presentation.Organizations;

internal sealed class InviteMemberEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("organizations/{id:guid}/members", async (Guid id, Request request, ICurrentActor actor, ISender sender) =>
            {
                if (!Enum.TryParse(request.Role, ignoreCase: true, out OrganizationRole role) ||
                    !Enum.IsDefined(role) ||
                    int.TryParse(request.Role, out _))
                {
                    return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Organizations.InvalidRole", detail: "Unknown role");
                }

                Result<Guid> result = await sender.Send(new InviteMemberCommand(actor.Id, id, request.Email, role));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .RequireAuthorization(AppPolicies.Organizer)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .WithTags(Tags.Organizations)
            .WithName("Invite Organization Member")
            .WithSummary("Invites a team member to the organization by email (owners)");
    }

    internal sealed record Request(string Email, string Role);
}
