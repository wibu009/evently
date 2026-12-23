using Evently.Modules.Payments.Application.Abstractions.Payments;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Stripe;

namespace Evently.Modules.Payments.Infrastructure.Payments.StripeGateway;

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
            Dispute dispute => dispute.PaymentIntentId,
            _ => null
        };

        return new WebhookReadResult(true, reference, stripeEvent.Type);
    }
}
