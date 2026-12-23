using Microsoft.AspNetCore.RateLimiting;
using Evently.Common.Security;
using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Ticketing.Application.Orders.RequestOrderCancellation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Ticketing.Presentation.Orders;

internal sealed class CancelOrderEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("orders/{id:guid}/cancel", async (Guid id, Request request, ICurrentActor actor, ISender sender) =>
            {
                Result result = await sender.Send(new RequestOrderCancellationCommand(id, actor.Id, request.Reason));

                return result.Match(() => Results.Accepted(), ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Checkout)
            .RequireAuthorization(Permissions.CancelOrder)
            .RequireAuthorization(AppPolicies.Customer)
            .WithTags(Tags.Orders)
            .WithName("Cancel Order")
            .Produces(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .WithSummary("Asks to cancel one of the caller's orders")
            .WithDescription("Unpaid orders are released (the payment session is closed first); paid orders follow the event's refund policy, like POST orders/{id}/refunds: refunded at once, passed to the organizer, or refused. Poll the order to follow it.");
    }

    internal sealed record Request(string? Reason);
}
