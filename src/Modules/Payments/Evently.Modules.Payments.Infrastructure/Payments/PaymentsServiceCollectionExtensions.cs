using Evently.Common.Infrastructure.Scheduling;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Application.Payments.RefundPayment;
using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.Infrastructure.Payments.FakeGateway;
using Evently.Modules.Payments.Infrastructure.Payments.Resilience;
using Evently.Modules.Payments.Infrastructure.Payments.StripeGateway;
using Evently.Modules.Payments.Infrastructure.Payments.Vault;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Stripe;

namespace Evently.Modules.Payments.Infrastructure.Payments;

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

        services.AddScoped<IPaymentRefundRepository, PaymentRefundRepository>();
        services.AddScoped<RefundEmails>();
        services.Configure<RefundsOptions>(configuration.GetSection("Payments:Refunds"));
        services.AddRecurringJob<ProcessDueRefundsJob>(sp => sp.GetRequiredService<IOptions<RefundsOptions>>().Value.IntervalInSeconds);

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
            services.AddSingleton<FakePaymentGateway>();
            services.AddSingleton<IPaymentGateway>(sp => sp.GetRequiredService<FakePaymentGateway>());
            services.AddSingleton<IPaymentSimulator>(sp => sp.GetRequiredService<FakePaymentGateway>());
            services.AddSingleton<IConnectedAccountOnboarding, FakeConnectedAccountOnboarding>();
        }

        return services;
    }
}
