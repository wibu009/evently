using Evently.Modules.Payments.Application.Abstractions.Payments;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Payments.Infrastructure.Payments;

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
