using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Common.Security;
using Evently.Modules.Payments.Application.Payments.ConfirmSellerRefund;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Payments.Presentation.Payments;

internal sealed class ConfirmSellerRefundEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("payments/{id:guid}/refunds/{refundId:guid}/settle", async (Guid id, Guid refundId, ICurrentActor actor, ISender sender) =>
            {
                Result result = await sender.Send(new ConfirmSellerRefundCommand(actor.Id, id, refundId));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .RequireAuthorization(AppPolicies.Organizer)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .WithTags(Tags.Payments)
            .WithName("Confirm Seller Refund")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .WithSummary("Confirms that the seller paid a buyer directly")
            .WithDescription("For refunds the payment gateway cannot send back itself. The buyer is told that the money is on its way.");
    }
}
