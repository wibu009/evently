using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Organizations.GetMyOrganizations;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Organizations;

internal sealed class GetMyOrganizationsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("organizations/mine", async (ICurrentActor actor, ISender sender) =>
            {
                // Seats invited by email become active the first time their owner opens Studio.
                await sender.Send(new Evently.Modules.Events.Application.Organizations.AcceptInvitations.AcceptInvitationsCommand(actor.Id, actor.VerifiedEmail));

                Result<IReadOnlyList<MyOrganizationResponse>> result = await sender.Send(new GetMyOrganizationsQuery(actor.Id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Get My Organizations")
            .WithSummary("Organizations the caller belongs to (accepts pending invitations first)");
    }
}
