using Microsoft.AspNetCore.RateLimiting;
using Evently.Common.Security;
using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Payments.Application.Payments.StartPayment;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Payments.Presentation.Payments;

internal sealed class StartPaymentEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("orders/{id:guid}/payment", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result<PaymentSessionResponse> result = await sender.Send(new StartPaymentCommand(id, actor.Id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Checkout)
            .RequireAuthorization(Permissions.CreateOrder)
            .RequireAuthorization(AppPolicies.Customer)
            .WithTags(Tags.Payments)
            .WithName("Start Payment")
            .Produces<PaymentSessionResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .WithSummary("Opens the payment session for one of the caller's pending orders")
            .WithDescription("Returns the gateway client secret the browser uses to collect card details directly with the gateway (card data never reaches Evently). The amount is the order total fixed at checkout. Calling it again resumes the same session.");
    }
}
