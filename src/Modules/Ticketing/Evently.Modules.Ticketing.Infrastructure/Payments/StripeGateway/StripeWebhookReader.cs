using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Stripe;

namespace Evently.Modules.Ticketing.Infrastructure.Payments.StripeGateway;

/// <summary>
/// Verifies the <c>Stripe-Signature</c> header (HMAC-SHA256 over the raw body, 5-minute
/// tolerance against replays) and extracts the PaymentIntent the event concerns.
/// </summary>
internal sealed class StripeWebhookReader(IOptions<PaymentsOptions> options, ILogger<StripeWebhookReader> logger)
    : IPaymentWebhookReader
{
    private const long ToleranceSeconds = 300;

    public WebhookReadResult Read(string payload, string? signatureHeader)
    {
        string secret = options.Value.Stripe.WebhookSecret;

        if (string.IsNullOrEmpty(secret) || string.IsNullOrEmpty(signatureHeader))
        {
            return new WebhookReadResult(false, null, null);
        }

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(payload, signatureHeader, secret, ToleranceSeconds, throwOnApiVersionMismatch: false);
        }
        catch (StripeException exception)
        {
            logger.LogWarning(exception, "Stripe webhook signature verification failed");
            return new WebhookReadResult(false, null, null);
        }

        string? reference = stripeEvent.Data.Object switch
        {
            PaymentIntent intent => intent.Id,
            Charge charge => charge.PaymentIntentId,
            Refund refund => refund.PaymentIntentId,
            _ => null
        };

        return new WebhookReadResult(true, reference, stripeEvent.Type);
    }
}
