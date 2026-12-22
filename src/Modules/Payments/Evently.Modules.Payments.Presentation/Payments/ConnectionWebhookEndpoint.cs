using Microsoft.AspNetCore.RateLimiting;
using Evently.Common.Security;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Application.Payments.ApplyGatewayState;
using Evently.Modules.Payments.Application.Payments.ReconcilePayment;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;

namespace Evently.Modules.Payments.Presentation.Payments;

internal sealed class ConnectionWebhookEndpoint : IEndpoint
{
    private const int MaxPayloadBytes = 256 * 1024;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("payments/webhooks/{provider}/{connectionId:guid}", HandleAsync)
            .RequireRateLimiting(RateLimitPolicies.Webhook)
            .AllowAnonymous()
            .ExcludeFromDescription()
            .WithName("Organization Payment Webhook");
    }

    private static async Task<IResult> HandleAsync(
        string provider,
        Guid connectionId,
        HttpRequest request,
        IPaymentGatewayResolver gatewayResolver,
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

        Dictionary<string, string> headers = new(StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, Microsoft.Extensions.Primitives.StringValues> header in request.Headers)
        {
            headers[header.Key] = header.Value.ToString();
        }

        WebhookReadResult webhook = await gatewayResolver.ReadConnectionWebhookAsync(
            connectionId,
            provider,
            payload,
            headers,
            cancellationToken);

        if (!webhook.IsAuthentic)
        {
            logger.LogWarning(
                "Rejected {Provider} webhook for connection {ConnectionId} due to invalid signature",
                provider,
                connectionId);
            return Results.BadRequest();
        }

        if (webhook.TransactionReference is null)
        {
            return Results.Ok();
        }

        Result<PaymentStatusResponse> result = await sender.Send(
            new ReconcilePaymentCommand(TransactionReference: webhook.TransactionReference, PaymentConnectionId: connectionId),
            cancellationToken);

        if (result.IsFailure && result.Error.Type != ErrorType.NotFound)
        {
            logger.LogError(
                "Connection {ConnectionId} webhook {EventType} for {Reference} failed: {Error}",
                connectionId,
                webhook.EventType,
                webhook.TransactionReference,
                result.Error.Description);
            return Results.StatusCode(StatusCodes.Status500InternalServerError);
        }

        return Results.Ok();
    }
}
