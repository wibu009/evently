using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Organizations.Application.Organizations;
using Evently.Modules.Organizations.Application.Organizations.RemoveMember;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Organizations.Presentation.Organizations;

internal sealed class RemoveMemberEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("organizations/{id:guid}/members/{memberId:guid}", async (Guid id, Guid memberId, ICurrentActor actor, ISender sender) =>
            {
                Result<MemberChangeResponse> result = await sender.Send(new RemoveMemberCommand(actor.Id, id, memberId));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .WithTags(Tags.Organizations)
            .WithName("Remove Organization Member")
            .WithSummary("Removes a member or revokes a pending invitation (owners)");
    }
}
