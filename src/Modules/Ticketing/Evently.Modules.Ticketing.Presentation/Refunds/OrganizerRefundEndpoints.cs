using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Common.Security;
using Evently.Modules.Ticketing.Application.Refunds.AnswerRefundRequest;
using Evently.Modules.Ticketing.Application.Refunds.GetOrderRefunds;
using Evently.Modules.Ticketing.Application.Refunds.GetRefundRequests;
using Evently.Modules.Ticketing.Application.Refunds.RefundTickets;
using Evently.Modules.Ticketing.Application.Refunds.RequestRefund;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Ticketing.Presentation.Refunds;

internal sealed class GetRefundRequestsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("organizations/{id:guid}/refund-requests", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result<IReadOnlyList<RefundTask>> result = await sender.Send(new GetRefundRequestsQuery(actor.Id, id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Refunds)
            .WithName("Get Refund Requests")
            .Produces<IReadOnlyList<RefundTask>>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithSummary("Refund requests to answer and refunds the seller has to pay by hand");
    }
}

internal sealed class GetOrderRefundsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("organizations/{id:guid}/orders/{orderId:guid}/refunds", async (Guid id, Guid orderId, ICurrentActor actor, ISender sender) =>
            {
                Result<OrderRefundsResponse> result = await sender.Send(new GetOrderRefundsQuery(actor.Id, id, orderId));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Refunds)
            .WithName("Get Order Refunds")
            .Produces<OrderRefundsResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithSummary("The tickets of one order, what each is worth, and its refunds");
    }
}

internal sealed class RefundTicketsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("organizations/{id:guid}/orders/{orderId:guid}/refunds", async (Guid id, Guid orderId, Request request, ICurrentActor actor, ISender sender) =>
            {
                Result<RefundResponse> result = await sender.Send(
                    new RefundTicketsCommand(actor.Id, id, orderId, request.TicketIds ?? [], request.Reason));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .WithTags(Tags.Refunds)
            .WithName("Refund Tickets")
            .Produces<RefundResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .WithSummary("Voids chosen tickets and returns their money (owners and finance; audited)");
    }

    internal sealed record Request(IReadOnlyCollection<Guid>? TicketIds, string? Reason);
}

internal sealed class ApproveRefundRequestEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("organizations/{id:guid}/refund-requests/{refundId:guid}/approve", async (Guid id, Guid refundId, Request request, ICurrentActor actor, ISender sender) =>
            {
                Result<RefundResponse> result = await sender.Send(new ApproveRefundRequestCommand(actor.Id, id, refundId, request.Note));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .WithTags(Tags.Refunds)
            .WithName("Approve Refund Request")
            .Produces<RefundResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .WithSummary("Agrees to a buyer's refund request (owners and finance; audited)");
    }

    internal sealed record Request(string? Note);
}

internal sealed class DeclineRefundRequestEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("organizations/{id:guid}/refund-requests/{refundId:guid}/decline", async (Guid id, Guid refundId, Request request, ICurrentActor actor, ISender sender) =>
            {
                Result result = await sender.Send(new DeclineRefundRequestCommand(actor.Id, id, refundId, request.Note ?? string.Empty));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .WithTags(Tags.Refunds)
            .WithName("Decline Refund Request")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .WithSummary("Turns a buyer's refund request down with a reason the buyer reads (owners and finance; audited)");
    }

    internal sealed record Request(string? Note);
}
