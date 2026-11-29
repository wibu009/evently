using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Application.Payments.ApplyGatewayState;
using Evently.Modules.Ticketing.Application.Payments.ReconcilePayment;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Evently.Modules.Ticketing.Presentation.Payments;

internal sealed class PaymentWebhookEndpoint : IEndpoint
{
    private const int MaxPayloadBytes = 256 * 1024;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("payments/webhooks/stripe", HandleAsync)
            .AllowAnonymous()
            .ExcludeFromDescription()
            .WithName("Stripe Webhook");
    }

    private static async Task<IResult> HandleAsync(
        HttpRequest request,
        IServiceProvider services,
        ISender sender,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        ILogger logger = loggerFactory.CreateLogger("Evently.Payments.Webhooks");

        IPaymentWebhookReader? reader = services.GetService<IPaymentWebhookReader>();
        if (reader is null)
        {
            return Results.NotFound();
        }

        if (request.ContentLength is > MaxPayloadBytes)
        {
            return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
        }

        // The signature covers the exact raw bytes, so the body must not be re-serialised.
        using var bodyReader = new StreamReader(request.Body);
        string payload = await bodyReader.ReadToEndAsync(cancellationToken);

        WebhookReadResult webhook = reader.Read(payload, request.Headers["Stripe-Signature"]);
        if (!webhook.IsAuthentic)
        {
            logger.LogWarning("Rejected a payment webhook with an invalid signature");
            return Results.BadRequest();
        }

        if (webhook.TransactionReference is null)
        {
            return Results.Ok();
        }

        // Even a verified event is only a hint: the state is re-read from the gateway.
        Result<PaymentStatusResponse> result = await sender.Send(
            new ReconcilePaymentCommand(TransactionReference: webhook.TransactionReference),
            cancellationToken);

        if (result.IsFailure && result.Error.Type != ErrorType.NotFound)
        {
            logger.LogError(
                "Payment webhook {EventType} for {Reference} could not be applied: {Error}",
                webhook.EventType,
                webhook.TransactionReference,
                result.Error.Description);

            // A 5xx makes the gateway retry the delivery later.
            return Results.StatusCode(StatusCodes.Status500InternalServerError);
        }

        return Results.Ok();
    }
}
