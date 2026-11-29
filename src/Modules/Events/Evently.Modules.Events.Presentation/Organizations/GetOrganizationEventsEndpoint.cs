using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Events.GetEvents;
using Evently.Modules.Events.Application.Organizations.GetOrganizationEvents;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Organizations;

internal sealed class GetOrganizationEventsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("organizations/{id:guid}/events", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result<IReadOnlyList<EventResponse>> result = await sender.Send(new GetOrganizationEventsQuery(actor.Id, id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Get Organization Events")
            .WithSummary("The organization's events, drafts included");
    }
}
