using Microsoft.AspNetCore.RateLimiting;
using Evently.Common.Security;
using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Ticketing.Application.Tickets.Transfers.OfferTicketTransfer;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Ticketing.Presentation.Tickets;

internal sealed class OfferTicketTransferEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("tickets/{id:guid}/transfers", async (Guid id, Request request, ICurrentActor actor, ISender sender) =>
            {
                Result<Guid> result = await sender.Send(
                    new OfferTicketTransferCommand(id, actor.Id, actor.VerifiedEmail, request.RecipientEmail, request.Message));

                return result.Match(transferId => Results.Created($"/ticket-transfers/{transferId}", new { id = transferId }), ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Checkout)
            .RequireAuthorization(Permissions.TransferTicket)
            .RequireAuthorization(AppPolicies.Customer)
            .RequireAuthorization(StepUpPolicies.SensitiveAction)
            .WithTags(Tags.Tickets)
            .WithName("Offer Ticket Transfer")
            .WithSummary("Offers a ticket to an email address (second factor required); nothing moves until the recipient accepts");
    }

    internal sealed record Request(string RecipientEmail, string? Message);
}
