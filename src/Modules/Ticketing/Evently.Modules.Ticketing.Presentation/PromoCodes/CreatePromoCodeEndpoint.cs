using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Ticketing.Application.PromoCodes.CreatePromoCode;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Ticketing.Presentation.PromoCodes;

internal sealed class CreatePromoCodeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("organizations/{organizationId:guid}/promo-codes", async (
                Guid organizationId,
                Request request,
                ICurrentActor actor,
                HttpContext httpContext,
                IAuthorizationService authorization,
                ISender sender) =>
            {
                CreatePromoCodeCommand command = new(
                    actor.Id,
                    organizationId,
                    request.Code,
                    request.DiscountType,
                    request.DiscountValue,
                    request.Currency,
                    request.MaxRedemptions,
                    request.ValidFromUtc,
                    request.ValidUntilUtc);

                // Small discounts are everyday work; one that nearly gives the tickets away needs a recent sign-in.
                if (command.IsLargeDiscount && await RecentSignIn.IsMissingAsync(authorization, httpContext.User))
                {
                    return RecentSignIn.Challenge();
                }

                Result<Guid> result = await sender.Send(command);

                return result.Match(
                    promoCodeId => Results.Created($"/promo-codes/{promoCodeId}", promoCodeId),
                    ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.PromoCodes)
            .WithName("Create Promo Code")
            .Produces(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithSummary("Creates a promo code for the organization (owners, managers)")
            .WithDescription("Creates a promo code with a percentage or fixed amount discount, an optional redemption limit, and an optional validity window.");
    }

    internal sealed record Request(
        string Code,
        int DiscountType,
        decimal DiscountValue,
        string Currency,
        int? MaxRedemptions,
        DateTime? ValidFromUtc,
        DateTime? ValidUntilUtc);
}
