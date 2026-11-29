using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Microsoft.Extensions.Logging;
using Stripe;

namespace Evently.Modules.Ticketing.Infrastructure.Payments.StripeGateway;

/// <summary>
/// Stripe PaymentIntents with client-side confirmation (Payment Element). Card data goes
/// straight from the browser to Stripe; this class only creates intents for server-side
/// amounts, reads their state, cancels them and refunds them.
/// <para>
/// With <paramref name="connectedAccountId"/> it acts on a seller's connected account (Stripe Connect direct charges):
/// the money settles in the seller's Stripe balance, Evently's fee is split off as an application fee and given back
/// pro rata on refunds.
/// </para>
/// </summary>
internal sealed class StripePaymentGateway(
    IStripeClient stripeClient,
    ILogger<StripePaymentGateway> logger,
    string? connectedAccountId = null) : IPaymentGateway
{
    public const string ProviderName = "stripe";

    private const string UnexpectedStateCode = "payment_intent_unexpected_state";

    public string Provider => ProviderName;

    private RequestOptions Options(string? idempotencyKey = null) =>
        new() { IdempotencyKey = idempotencyKey, StripeAccount = connectedAccountId };

    public async Task<GatewaySession> OpenSessionAsync(GatewaySessionRequest request, CancellationToken cancellationToken = default)
    {
        var service = new PaymentIntentService(stripeClient);
        long expectedAmount = CurrencyMinorUnits.ToMinorUnits(request.Amount, request.Currency);
        long? applicationFee = null;
        if (connectedAccountId is not null && request.PlatformFee > 0)
        {
            applicationFee = CurrencyMinorUnits.ToMinorUnits(request.PlatformFee, request.Currency);
        }

        PaymentIntent intent = request.ExistingTransactionReference is not null
            ? await service.GetAsync(request.ExistingTransactionReference, requestOptions: Options(), cancellationToken: cancellationToken)
            : await service.CreateAsync(
                new PaymentIntentCreateOptions
                {
                    Amount = expectedAmount,
                    Currency = request.Currency.ToLowerInvariant(),
                    Description = request.Description,
                    AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions { Enabled = true },
                    ApplicationFeeAmount = applicationFee,
                    Metadata = new Dictionary<string, string>
                    {
                        ["payment_id"] = request.PaymentId.ToString(),
                        ["order_id"] = request.OrderId.ToString(),
                        ["customer_id"] = request.CustomerId.ToString()
                    }
                },
                // One intent per payment, even if two browser tabs start paying at once.
                Options($"evently-intent-{request.PaymentId:N}"),
                cancellationToken);

        // Intents are never trusted blindly: amount and currency must match the order.
        if (intent.Amount != expectedAmount ||
            !string.Equals(intent.Currency, request.Currency, StringComparison.OrdinalIgnoreCase) ||
            (intent.Metadata.TryGetValue("payment_id", out string? paymentId) && paymentId != request.PaymentId.ToString()))
        {
            logger.LogCritical(
                "PaymentIntent {IntentId} does not match payment {PaymentId} ({Amount} {Currency})",
                intent.Id,
                request.PaymentId,
                request.Amount,
                request.Currency);

            throw new InvalidOperationException($"PaymentIntent {intent.Id} does not match payment {request.PaymentId}.");
        }

        return new GatewaySession(intent.Id, intent.ClientSecret, Map(intent));
    }

    public async Task<GatewayPaymentState> GetStateAsync(string transactionReference, CancellationToken cancellationToken = default)
    {
        PaymentIntent intent = await new PaymentIntentService(stripeClient).GetAsync(
            transactionReference,
            requestOptions: Options(),
            cancellationToken: cancellationToken);

        return Map(intent);
    }

    public async Task<GatewayPaymentState> CancelAsync(string transactionReference, CancellationToken cancellationToken = default)
    {
        var service = new PaymentIntentService(stripeClient);
        PaymentIntent intent = await service.GetAsync(transactionReference, requestOptions: Options(), cancellationToken: cancellationToken);

        if (intent.Status is "succeeded" or "canceled" or "processing")
        {
            return Map(intent);
        }

        try
        {
            intent = await service.CancelAsync(
                transactionReference,
                new PaymentIntentCancelOptions { CancellationReason = "abandoned" },
                Options($"evently-cancel-{transactionReference}"),
                cancellationToken);
        }
        catch (StripeException exception) when (exception.StripeError?.Code == UnexpectedStateCode)
        {
            // The customer completed the payment between our read and the cancel: re-read.
            intent = await service.GetAsync(transactionReference, requestOptions: Options(), cancellationToken: cancellationToken);
        }

        return Map(intent);
    }

    public async Task RefundAsync(string transactionReference, decimal amount, string currency, Guid refundId, CancellationToken cancellationToken = default)
    {
        await new RefundService(stripeClient).CreateAsync(
            new RefundCreateOptions
            {
                PaymentIntent = transactionReference,
                Amount = CurrencyMinorUnits.ToMinorUnits(amount, currency),
                Metadata = new Dictionary<string, string> { ["refund_id"] = refundId.ToString() },
                // The fee comes back pro rata with the refund: Evently does not keep a fee on money returned to fans.
                RefundApplicationFee = connectedAccountId is not null ? true : null
            },
            // Retries of the same refund (outbox redelivery) resolve to the same Stripe refund.
            Options($"evently-refund-{refundId:N}"),
            cancellationToken);
    }

    private static GatewayPaymentState Map(PaymentIntent intent) =>
        intent.Status switch
        {
            "succeeded" => new GatewayPaymentState(
                GatewayPaymentStatus.Succeeded,
                CurrencyMinorUnits.FromMinorUnits(intent.AmountReceived, intent.Currency),
                intent.Currency.ToUpperInvariant()),
            "processing" => new GatewayPaymentState(GatewayPaymentStatus.Processing),
            "canceled" => new GatewayPaymentState(GatewayPaymentStatus.Canceled),
            "requires_payment_method" when intent.LastPaymentError is not null => new GatewayPaymentState(
                GatewayPaymentStatus.Declined,
                FailureReason: intent.LastPaymentError.Message ?? "The payment was declined.",
                AttemptReference: intent.LatestChargeId ?? intent.LastPaymentError.PaymentMethod?.Id ?? intent.LastPaymentError.Code),
            _ => new GatewayPaymentState(GatewayPaymentStatus.AwaitingCustomer)
        };
}
