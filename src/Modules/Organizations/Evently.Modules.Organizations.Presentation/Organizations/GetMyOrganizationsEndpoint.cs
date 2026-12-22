using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Organizations.Application.Organizations.AcceptInvitations;
using Evently.Modules.Organizations.Application.Organizations.GetMyOrganizations;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Organizations.Presentation.Organizations;

internal sealed class GetMyOrganizationsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("organizations/mine", async (ICurrentActor actor, ISender sender) =>
            {
                await sender.Send(new AcceptInvitationsCommand(actor.Id, actor.VerifiedEmail));

                Result<IReadOnlyList<MyOrganizationResponse>> result =
                    await sender.Send(new GetMyOrganizationsQuery(actor.Id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Get My Organizations")
            .WithSummary("Lists every organization the caller belongs to (after accepting any pending invitations)");
    }
}
