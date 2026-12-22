using Microsoft.AspNetCore.RateLimiting;
using Evently.Common.Security;
using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Application.Payments.ApplyGatewayState;
using Evently.Modules.Payments.Application.Payments.Connections;
using Evently.Modules.Payments.Application.Payments.ReconcilePayment;
using Evently.Modules.Payments.Domain.Payments;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;

namespace Evently.Modules.Payments.Presentation.Payments;

internal sealed class StripeConnectEndpoint : IEndpoint
{
    private const int MaxPayloadBytes = 256 * 1024;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("organizations/{id:guid}/payment-connections/options", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result<PaymentProviderOptionsResponse> result = await sender.Send(new GetPaymentProviderOptionsQuery(actor.Id, id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Payments)
            .WithName("Get Payment Provider Options")
            .WithSummary("Which gateways the organization can connect here");

        app.MapPost("organizations/{id:guid}/payment-connections/stripe-connect", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result<StripeConnectLinkResponse> result = await sender.Send(new StartStripeConnectCommand(actor.Id, id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .RequireAuthorization(AppPolicies.Organizer)
            .RequireAuthorization(StepUpPolicies.RecentSensitiveAction)
            .WithTags(Tags.Payments)
            .WithName("Start Stripe Connect")
            .WithSummary("Creates (or resumes) the seller's Stripe account and returns Stripe's onboarding link (owners)");

        app.MapPost("organizations/{id:guid}/payment-connections/{connectionId:guid}/stripe-connect/refresh", async (
                Guid id,
                Guid connectionId,
                ICurrentActor actor,
                ISender sender) =>
            {
                Result<PaymentConnectionResponse> result = await sender.Send(new RefreshStripeConnectCommand(actor.Id, id, connectionId));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Payments)
            .WithName("Refresh Stripe Connect")
            .WithSummary("Reads the connected Stripe account back after onboarding (owners)");

        app.MapPost("payments/webhooks/stripe-connect", HandleWebhookAsync)
            .RequireRateLimiting(RateLimitPolicies.Webhook)
            .AllowAnonymous()
            .ExcludeFromDescription()
            .WithName("Stripe Connect Webhook");
    }

    private static async Task<IResult> HandleWebhookAsync(
        HttpRequest request,
        IPaymentGatewayResolver gatewayResolver,
        IPaymentConnectionRepository connectionRepository,
        ISender sender,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        ILogger logger = loggerFactory.CreateLogger("Evently.Payments.Webhooks");

        if (request.ContentLength is > MaxPayloadBytes)
        {
            return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
        }

        using var bodyReader = new StreamReader(request.Body);
        string payload = await bodyReader.ReadToEndAsync(cancellationToken);

        ConnectWebhookReadResult webhook = gatewayResolver.ReadStripeConnectWebhook(payload, request.Headers["Stripe-Signature"].ToString());
        if (!webhook.IsAuthentic)
        {
            logger.LogWarning("Rejected Stripe Connect webhook due to an invalid signature");
            return Results.BadRequest();
        }

        if (webhook.AccountId is null)
        {
            return Results.Ok();
        }

        if (webhook.EventType is "account.updated" or "account.application.deauthorized")
        {
            Result synced = await sender.Send(new SyncConnectedAccountCommand(webhook.AccountId), cancellationToken);
            return synced.IsSuccess ? Results.Ok() : Results.StatusCode(StatusCodes.Status500InternalServerError);
        }

        if (webhook.TransactionReference is null)
        {
            return Results.Ok();
        }

        PaymentConnection? connection = await connectionRepository.GetByExternalAccountAsync(webhook.AccountId, cancellationToken);
        if (connection is null)
        {
            return Results.Ok();
        }

        Result<PaymentStatusResponse> result = await sender.Send(
            new ReconcilePaymentCommand(TransactionReference: webhook.TransactionReference, PaymentConnectionId: connection.Id),
            cancellationToken);

        if (result.IsFailure && result.Error.Type != ErrorType.NotFound)
        {
            logger.LogError(
                "Stripe Connect webhook {EventType} for {Reference} failed: {Error}",
                webhook.EventType,
                webhook.TransactionReference,
                result.Error.Description);
            return Results.StatusCode(StatusCodes.Status500InternalServerError);
        }

        return Results.Ok();
    }
}
