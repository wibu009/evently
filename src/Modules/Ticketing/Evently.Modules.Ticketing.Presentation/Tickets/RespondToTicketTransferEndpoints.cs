using Microsoft.AspNetCore.RateLimiting;
using Evently.Common.Security;
using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Ticketing.Application.Tickets.Transfers.AcceptTicketTransfer;
using Evently.Modules.Ticketing.Application.Tickets.Transfers.CloseTicketTransfer;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Ticketing.Presentation.Tickets;

internal sealed class AcceptTicketTransferEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("ticket-transfers/{id:guid}/accept", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result result = await sender.Send(new AcceptTicketTransferCommand(id, actor.Id, actor.VerifiedEmail));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Checkout)
            .RequireAuthorization(Permissions.GetTickets)
            .RequireAuthorization(AppPolicies.Customer)
            .WithTags(Tags.Tickets)
            .WithName("Accept Ticket Transfer")
            .WithSummary("Takes a ticket offered to my verified email; the ticket gets a new code");
    }
}

internal sealed class DeclineTicketTransferEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("ticket-transfers/{id:guid}/decline", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result result = await sender.Send(new CloseTicketTransferCommand(id, actor.Id, actor.VerifiedEmail, CloseTransferAction.Decline));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(Permissions.GetTickets)
            .RequireAuthorization(AppPolicies.Customer)
            .WithTags(Tags.Tickets)
            .WithName("Decline Ticket Transfer")
            .WithSummary("Turns down a ticket offered to me");
    }
}

internal sealed class CancelTicketTransferEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("ticket-transfers/{id:guid}/cancel", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result result = await sender.Send(new CloseTicketTransferCommand(id, actor.Id, actor.VerifiedEmail, CloseTransferAction.Cancel));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(Permissions.GetTickets)
            .RequireAuthorization(AppPolicies.Customer)
            .WithTags(Tags.Tickets)
            .WithName("Cancel Ticket Transfer")
            .WithSummary("Takes back a ticket I offered (until it is accepted)");
    }
}
