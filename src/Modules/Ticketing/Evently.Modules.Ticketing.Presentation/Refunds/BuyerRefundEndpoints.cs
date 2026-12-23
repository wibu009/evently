using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Common.Security;
using Evently.Modules.Ticketing.Application.Refunds.GetRefundOptions;
using Evently.Modules.Ticketing.Application.Refunds.RequestRefund;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Ticketing.Presentation.Refunds;

internal sealed class GetRefundOptionsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("orders/{id:guid}/refund-options", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result<RefundOptionsResponse> result = await sender.Send(new GetRefundOptionsQuery(id, actor.Id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(Permissions.GetOrders)
            .RequireAuthorization(AppPolicies.Customer)
            .WithTags(Tags.Refunds)
            .WithName("Get Refund Options")
            .Produces<RefundOptionsResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithSummary("Which tickets of the caller's order can be given back now, and what became of earlier refunds");
    }
}

internal sealed class RequestRefundEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("orders/{id:guid}/refunds", async (Guid id, Request request, ICurrentActor actor, ISender sender) =>
            {
                Result<RefundResponse> result = await sender.Send(new RequestRefundCommand(id, actor.Id, request.TicketIds, request.Reason));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Checkout)
            .RequireAuthorization(Permissions.CancelOrder)
            .RequireAuthorization(AppPolicies.Customer)
            .WithTags(Tags.Refunds)
            .WithName("Request Refund")
            .Produces<RefundResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .WithSummary("Gives tickets of the caller's order back")
            .WithDescription("Refunds at once when the event's policy promises it; otherwise the organizer gets a request (status Requested). The amount always comes from the server.");
    }

    internal sealed record Request(IReadOnlyCollection<Guid>? TicketIds, string? Reason);
}
