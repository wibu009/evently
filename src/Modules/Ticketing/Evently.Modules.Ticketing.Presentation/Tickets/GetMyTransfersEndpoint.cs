using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Ticketing.Application.Tickets.Transfers.GetMyTransfers;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Ticketing.Presentation.Tickets;

internal sealed class GetMyTransfersEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("ticket-transfers", async (ICurrentActor actor, ISender sender) =>
            {
                Result<IReadOnlyList<TicketTransferResponse>> result = await sender.Send(new GetMyTransfersQuery(actor.Id, actor.VerifiedEmail));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(Permissions.GetTickets)
            .RequireAuthorization(AppPolicies.Customer)
            .WithTags(Tags.Tickets)
            .WithName("Get My Ticket Transfers")
            .WithSummary("Transfers I sent and transfers offered to my verified email");
    }
}
