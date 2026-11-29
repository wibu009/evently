using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Infrastructure.Payments;

/// <summary>Exposes only the browser-safe part of the payment configuration.</summary>
internal sealed class PaymentClientConfigurationProvider(IOptions<PaymentsOptions> options, IPaymentGateway gateway)
    : IPaymentClientConfigurationProvider
{
    public PaymentClientConfiguration Get()
    {
        PaymentsOptions value = options.Value;

        return value.Provider == PaymentProvider.Stripe
            ? new PaymentClientConfiguration(gateway.Provider, value.Stripe.PublishableKey, value.Stripe.IsTestMode)
            : new PaymentClientConfiguration(gateway.Provider, null, TestMode: true);
    }
}
