using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Infrastructure.Payments.FakeGateway;
using Evently.Modules.Ticketing.Infrastructure.Payments.Resilience;
using Evently.Modules.Ticketing.Infrastructure.Payments.StripeGateway;
using Evently.Modules.Ticketing.Infrastructure.Payments.Vault;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Stripe;

namespace Evently.Modules.Ticketing.Infrastructure.Payments;

internal static class PaymentsServiceCollectionExtensions
{
    public static IServiceCollection AddPayments(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<PaymentsOptions>()
            .Bind(configuration.GetSection(PaymentsOptions.SectionName))
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<PaymentsOptions>, PaymentsOptionsValidator>();
        services.AddSingleton<IPaymentClientConfigurationProvider, PaymentClientConfigurationProvider>();
        services.AddSingleton<ICredentialVault, AesGcmEnvelopeCredentialVault>();
        services.AddSingleton<ConnectionCircuitBreaker>();

        services.AddHttpClient("payos", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        services.AddScoped<IPaymentConnectionRepository, PaymentConnectionRepository>();
        services.AddScoped<IPaymentGatewayResolver, PaymentGatewayResolver>();

        PaymentsOptions options = configuration.GetSection(PaymentsOptions.SectionName).Get<PaymentsOptions>() ?? new PaymentsOptions();

        if (options.Provider == PaymentProvider.Stripe)
        {
            services.AddSingleton<IStripeClient>(sp =>
                new StripeClient(sp.GetRequiredService<IOptions<PaymentsOptions>>().Value.Stripe.SecretKey));
            services.AddSingleton<IPaymentGateway>(sp => new StripePaymentGateway(
                sp.GetRequiredService<IStripeClient>(),
                sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<StripePaymentGateway>>()));
            services.AddSingleton<IPaymentWebhookReader, StripeWebhookReader>();
            services.AddSingleton<IConnectedAccountOnboarding, StripeConnectOnboarding>();
        }
        else
        {
            // The validator refuses this outside Development; the simulator endpoint only
            // exists because this object also implements IPaymentSimulator.
            services.AddSingleton<FakePaymentGateway>();
            services.AddSingleton<IPaymentGateway>(sp => sp.GetRequiredService<FakePaymentGateway>());
            services.AddSingleton<IPaymentSimulator>(sp => sp.GetRequiredService<FakePaymentGateway>());
            services.AddSingleton<IConnectedAccountOnboarding, FakeConnectedAccountOnboarding>();
        }

        return services;
    }
}
