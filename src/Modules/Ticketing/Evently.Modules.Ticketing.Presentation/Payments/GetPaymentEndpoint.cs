using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Ticketing.Application.Payments.GetPayment;
using Evently.Modules.Ticketing.Application.Payments;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Ticketing.Presentation.Payments;

internal sealed class GetPaymentEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("payments/{id:guid}", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result<PaymentResponse> result = await sender.Send(new GetPaymentQuery(id, actor.Id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(Permissions.GetPayments)
            .RequireAuthorization(AppPolicies.Customer)
            .WithTags(Tags.Payments)
            .WithName("Get Payment")
            .Produces<PaymentResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithSummary("Retrieves a payment by its unique identifier")
            .WithDescription("Fetches the details of a payment, including its lifecycle status and refunded amount. Returns the payment if found, or an error if the payment does not exist.");
    }
}
