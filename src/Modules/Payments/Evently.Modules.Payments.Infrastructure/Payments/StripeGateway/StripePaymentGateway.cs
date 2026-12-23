using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Domain.Payments;
using Microsoft.Extensions.Logging;
using Stripe;
using System.Net;

namespace Evently.Modules.Payments.Infrastructure.Payments.StripeGateway;

internal sealed class StripePaymentGateway(
    IStripeClient stripeClient,
    ILogger<StripePaymentGateway> logger,
    string? connectedAccountId = null) : IPaymentGateway
{
    public const string ProviderName = "stripe";

    private const string RefundIdKey = "refund_id";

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
                Options($"evently-intent-{request.PaymentId:N}"),
                cancellationToken);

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
            intent = await service.GetAsync(transactionReference, requestOptions: Options(), cancellationToken: cancellationToken);
        }

        return Map(intent);
    }

    public async Task<GatewayRefundResult> RefundAsync(string transactionReference, decimal amount, string currency, Guid refundId, CancellationToken cancellationToken = default)
    {
        var service = new RefundService(stripeClient);

        // Stripe forgets idempotency keys after a day and refunds are retried for longer than that.
        StripeList<Refund> existing = await ListRefundsAsync(service, transactionReference, cancellationToken);
        if (existing.Data.Find(r => EventlyRefundId(r) == refundId) is { } sent)
        {
            return Result(sent);
        }

        try
        {
            Refund refund = await service.CreateAsync(
                new RefundCreateOptions
                {
                    PaymentIntent = transactionReference,
                    Amount = CurrencyMinorUnits.ToMinorUnits(amount, currency),
                    Metadata = new Dictionary<string, string> { [RefundIdKey] = refundId.ToString() },
                    RefundApplicationFee = connectedAccountId is not null ? true : null
                },
                Options($"evently-refund-{refundId:N}"),
                cancellationToken);

            return Result(refund);
        }
        catch (StripeException exception) when (exception.HttpStatusCode is HttpStatusCode.BadRequest or HttpStatusCode.PaymentRequired)
        {
            // The code is stable and safe to show; Stripe's message may quote account details.
            logger.LogError(exception, "Stripe refused refund {RefundId}", refundId);
            return new GatewayRefundResult(GatewayRefundOutcome.Refused, Reason: $"Stripe: {exception.StripeError?.Code ?? "request refused"}");
        }
        catch (StripeException exception) when ((int)exception.HttpStatusCode is 0 or 429 or >= 500)
        {
            throw new GatewayUnavailableException("Stripe is temporarily unavailable.", exception);
        }
    }

    public async Task<GatewayMoneyBack> GetMoneyBackAsync(string transactionReference, CancellationToken cancellationToken = default)
    {
        StripeList<Refund> refunds = await ListRefundsAsync(new RefundService(stripeClient), transactionReference, cancellationToken);

        GatewayRefundRecord[] records =
        [
            .. refunds.Data.Select(r => new GatewayRefundRecord(
                r.Id,
                EventlyRefundId(r),
                CurrencyMinorUnits.FromMinorUnits(r.Amount, r.Currency),
                r.Status is "failed" or "canceled",
                r.FailureReason is null ? null : $"Stripe: {r.FailureReason}"))
        ];

        return new GatewayMoneyBack(records, await GetDisputeAsync(transactionReference, cancellationToken));
    }

    private Task<StripeList<Refund>> ListRefundsAsync(RefundService service, string transactionReference, CancellationToken cancellationToken) =>
        service.ListAsync(new RefundListOptions { PaymentIntent = transactionReference, Limit = 100 }, Options(), cancellationToken);

    private async Task<GatewayDispute?> GetDisputeAsync(string transactionReference, CancellationToken cancellationToken)
    {
        StripeList<Dispute> disputes;
        try
        {
            disputes = await new DisputeService(stripeClient).ListAsync(
                new DisputeListOptions { PaymentIntent = transactionReference, Limit = 10 },
                Options(),
                cancellationToken);
        }
        catch (StripeException exception) when (exception.HttpStatusCode == HttpStatusCode.Forbidden)
        {
            // A restricted key without the "Disputes: read" permission must not take the seller's connection down.
            logger.LogWarning(exception, "The Stripe key may not read disputes; payment {Reference} is not checked for them", transactionReference);
            return null;
        }

        // Inquiries (warning_*) have not taken any money yet and may be settled with a normal refund.
        return disputes.Data.Find(d => DisputeStatus(d) != PaymentDisputeStatus.None) is { } dispute
            ? new GatewayDispute(dispute.Id, DisputeStatus(dispute), CurrencyMinorUnits.FromMinorUnits(dispute.Amount, dispute.Currency))
            : null;
    }

    private static PaymentDisputeStatus DisputeStatus(Dispute dispute) => dispute.Status switch
    {
        "needs_response" or "under_review" => PaymentDisputeStatus.Open,
        "won" => PaymentDisputeStatus.Won,
        "lost" => PaymentDisputeStatus.Lost,
        _ => PaymentDisputeStatus.None
    };

    private static Guid? EventlyRefundId(Refund refund) =>
        refund.Metadata is not null && refund.Metadata.TryGetValue(RefundIdKey, out string? value) && Guid.TryParse(value, out Guid id) ? id : null;

    private static GatewayRefundResult Result(Refund refund) =>
        refund.Status is "failed" or "canceled"
            ? new GatewayRefundResult(GatewayRefundOutcome.Failed, refund.Id, $"Stripe: {refund.FailureReason ?? refund.Status}")
            : new GatewayRefundResult(GatewayRefundOutcome.Accepted, refund.Id);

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
