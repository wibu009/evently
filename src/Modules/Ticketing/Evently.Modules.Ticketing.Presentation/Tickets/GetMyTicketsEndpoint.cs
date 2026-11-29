using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Ticketing.Application.Tickets.GetMyTickets;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Ticketing.Presentation.Tickets;

internal sealed class GetMyTicketsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("tickets/mine", async (ICurrentActor actor, ISender sender) =>
            {
                Result<IReadOnlyList<MyTicketResponse>> result = await sender.Send(new GetMyTicketsQuery(actor.Id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(Permissions.GetTickets)
            .RequireAuthorization(AppPolicies.Customer)
            .WithTags(Tags.Tickets)
            .WithName("Get My Tickets")
            .WithSummary("Tickets I hold now (bought or received), soonest event first");
    }
}
