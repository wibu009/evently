using Microsoft.AspNetCore.RateLimiting;
using Evently.Common.Security;
using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Payments.Application.Payments.ApplyGatewayState;
using Evently.Modules.Payments.Application.Payments.ReconcilePayment;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Payments.Presentation.Payments;

internal sealed class SyncPaymentEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("orders/{id:guid}/payment/sync", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result<PaymentStatusResponse> result = await sender.Send(new ReconcilePaymentCommand(OrderId: id, CustomerId: actor.Id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Checkout)
            .RequireAuthorization(Permissions.CreateOrder)
            .RequireAuthorization(AppPolicies.Customer)
            .WithTags(Tags.Payments)
            .WithName("Sync Payment")
            .Produces<PaymentStatusResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithSummary("Re-reads the payment state from the gateway")
            .WithDescription("Called by the browser after the customer confirms. The state is read server-to-gateway, never taken from the client, so it is safe to call at any time.");
    }
}
