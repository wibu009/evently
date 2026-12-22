using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Common.Security;
using Evently.Modules.Ticketing.Application.Revenue.RevealBuyerEmail;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Ticketing.Presentation.Revenue;

internal sealed class RevealBuyerEmailEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("organizations/{id:guid}/orders/{orderId:guid}/buyer-email", async (Guid id, Guid orderId, ICurrentActor actor, ISender sender) =>
            {
                Result<BuyerEmailResponse> result = await sender.Send(new RevealBuyerEmailCommand(actor.Id, id, orderId));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .WithTags("Revenue")
            .WithName("Reveal Buyer Email")
            .Produces<BuyerEmailResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithSummary("Shows the email address of one buyer; every use is written to the audit log (owners, managers, finance)");
    }
}
