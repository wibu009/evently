using System.Net;
using System.Text.Json.Serialization;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.Infrastructure.Payments.StripeGateway;
using Microsoft.Extensions.Logging;
using Stripe;

namespace Evently.Modules.Payments.Infrastructure.Payments.Adapters;

internal sealed record StripeConnectionCredentials(
    [property: JsonPropertyName("secretKey")] string SecretKey,
    [property: JsonPropertyName("publishableKey")] string? PublishableKey,
    [property: JsonPropertyName("webhookSecret")] string? WebhookSecret,
    [property: JsonPropertyName("connectedAccountId")] string? ConnectedAccountId);

internal sealed class StripeDirectGateway(
    StripeConnectionCredentials credentials,
    ILoggerFactory loggerFactory) : IPaymentGateway
{
    private const long WebhookToleranceSeconds = 300;

    private readonly StripePaymentGateway _inner = new(
        new StripeClient(credentials.SecretKey),
        loggerFactory.CreateLogger<StripePaymentGateway>());

    public string Provider => StripePaymentGateway.ProviderName;

    public async Task<GatewaySession> OpenSessionAsync(GatewaySessionRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _inner.OpenSessionAsync(request, cancellationToken);
        }
        catch (StripeException ex) when (ex.HttpStatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new GatewayAuthenticationException(ex.Message, ex);
        }
        catch (StripeException ex) when ((int)ex.HttpStatusCode >= 500)
        {
            throw new GatewayUnavailableException(ex.Message, ex);
        }
    }

    public async Task<GatewayPaymentState> GetStateAsync(string transactionReference, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _inner.GetStateAsync(transactionReference, cancellationToken);
        }
        catch (StripeException ex) when (ex.HttpStatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new GatewayAuthenticationException(ex.Message, ex);
        }
        catch (StripeException ex) when ((int)ex.HttpStatusCode >= 500)
        {
            throw new GatewayUnavailableException(ex.Message, ex);
        }
    }

    public async Task<GatewayPaymentState> CancelAsync(string transactionReference, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _inner.CancelAsync(transactionReference, cancellationToken);
        }
        catch (StripeException ex) when (ex.HttpStatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new GatewayAuthenticationException(ex.Message, ex);
        }
        catch (StripeException ex) when ((int)ex.HttpStatusCode >= 500)
        {
            throw new GatewayUnavailableException(ex.Message, ex);
        }
    }

    public async Task<GatewayRefundResult> RefundAsync(string transactionReference, decimal amount, string currency, Guid refundId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _inner.RefundAsync(transactionReference, amount, currency, refundId, cancellationToken);
        }
        catch (StripeException ex) when (ex.HttpStatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new GatewayAuthenticationException(ex.Message, ex);
        }
        catch (StripeException ex) when ((int)ex.HttpStatusCode >= 500)
        {
            throw new GatewayUnavailableException(ex.Message, ex);
        }
    }

    public async Task<GatewayMoneyBack> GetMoneyBackAsync(string transactionReference, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _inner.GetMoneyBackAsync(transactionReference, cancellationToken);
        }
        catch (StripeException ex) when (ex.HttpStatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new GatewayAuthenticationException(ex.Message, ex);
        }
        catch (StripeException ex) when ((int)ex.HttpStatusCode >= 500)
        {
            throw new GatewayUnavailableException(ex.Message, ex);
        }
    }

    public static async Task<GatewayVerificationResult> VerifyAsync(
        PaymentConnectionMode mode,
        StripeConnectionCredentials credentials,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(credentials.SecretKey))
        {
            return new GatewayVerificationResult(false, "Stripe secret key is required.", null);
        }

        bool keyIsTest = credentials.SecretKey.Contains("_test_", StringComparison.Ordinal);
        bool keyIsLive = credentials.SecretKey.Contains("_live_", StringComparison.Ordinal);
        if (!keyIsTest && !keyIsLive)
        {
            return new GatewayVerificationResult(false, "Stripe secret key must be a valid sk_test_/sk_live_/rk_test_/rk_live_ key.", null);
        }

        if (mode == PaymentConnectionMode.Live && !keyIsLive)
        {
            return new GatewayVerificationResult(false, "Live mode requires a live Stripe key.", null);
        }

        if (mode == PaymentConnectionMode.Test && !keyIsTest)
        {
            return new GatewayVerificationResult(false, "Test mode requires a test Stripe key.", null);
        }

        if (!string.IsNullOrWhiteSpace(credentials.PublishableKey))
        {
            bool pubIsTest = credentials.PublishableKey.Contains("_test_", StringComparison.Ordinal);
            if (pubIsTest != keyIsTest)
            {
                return new GatewayVerificationResult(false, "Publishable key mode does not match secret key mode.", null);
            }
        }

        try
        {
            var client = new StripeClient(credentials.SecretKey);
            Account account = await new AccountService(client).GetSelfAsync(cancellationToken: cancellationToken);
            return new GatewayVerificationResult(true, null, ICredentialVault.ComputeSha256Hex($"stripe:{account.Id}"));
        }
        catch (StripeException ex)
        {
            return new GatewayVerificationResult(false, ex.StripeError?.Message ?? ex.Message, null);
        }
    }

    public static WebhookReadResult ReadWebhook(
        string payload,
        string? signatureHeader,
        string? activeSecret,
        string? previousSecret)
    {
        if (string.IsNullOrWhiteSpace(signatureHeader))
        {
            return new WebhookReadResult(false, null, null);
        }

        if (!string.IsNullOrWhiteSpace(activeSecret) &&
            TryConstruct(payload, signatureHeader, activeSecret) is { IsAuthentic: true } first)
        {
            return first;
        }

        if (!string.IsNullOrWhiteSpace(previousSecret) &&
            TryConstruct(payload, signatureHeader, previousSecret) is { IsAuthentic: true } second)
        {
            return second;
        }

        return new WebhookReadResult(false, null, null);
    }

    private static WebhookReadResult TryConstruct(string payload, string signatureHeader, string secret)
    {
        try
        {
            Event stripeEvent = EventUtility.ConstructEvent(
                payload,
                signatureHeader,
                secret,
                WebhookToleranceSeconds,
                throwOnApiVersionMismatch: false);

            string? reference = stripeEvent.Data.Object switch
            {
                PaymentIntent intent => intent.Id,
                Charge charge => charge.PaymentIntentId,
                Refund refund => refund.PaymentIntentId,
                Dispute dispute => dispute.PaymentIntentId,
                _ => null
            };

            return new WebhookReadResult(true, reference, stripeEvent.Type);
        }
        catch (StripeException)
        {
            return new WebhookReadResult(false, null, null);
        }
    }
}
