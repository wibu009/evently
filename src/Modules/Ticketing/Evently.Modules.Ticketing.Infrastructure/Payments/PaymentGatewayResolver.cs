#pragma warning disable CA1055 // Webhook URL is returned as a display string for Studio copy-paste.

using System.Text.Json;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Email;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Infrastructure.Payments.Adapters;
using Evently.Modules.Ticketing.Infrastructure.Payments.FakeGateway;
using Evently.Modules.Ticketing.Infrastructure.Payments.Resilience;
using Evently.Modules.Ticketing.Infrastructure.Payments.StripeGateway;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Infrastructure.Payments;

internal sealed class PaymentGatewayResolver(
    IPaymentConnectionRepository connectionRepository,
    ICredentialVault credentialVault,
    ConnectionCircuitBreaker circuitBreaker,
    IHttpClientFactory httpClientFactory,
    IOptions<PaymentsOptions> options,
    ISellerStore sellerStore,
    IEmailSender emailSender,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork,
    IServiceProvider serviceProvider,
    IConnectedAccountOnboarding connectOnboarding,
    ILoggerFactory loggerFactory) : IPaymentGatewayResolver
{
    private const long ConnectWebhookToleranceSeconds = 300;

    public bool RequireOrganizerConnection => options.Value.RequireOrganizerConnection;

    public int ConnectionChangeCooldownHours => options.Value.ConnectionChangeCooldownHours;

    public bool IsProviderAvailable(PaymentConnectionProvider provider) => provider switch
    {
        PaymentConnectionProvider.PayOs => true,
        PaymentConnectionProvider.StripeConnect => connectOnboarding.IsAvailable,
        PaymentConnectionProvider.Fake => serviceProvider.GetService<FakePaymentGateway>() is not null,
        _ => false
    };

    public string GetWebhookUrl(PaymentConnectionProvider provider, Guid connectionId)
    {
        string baseUrl = options.Value.PublicApiBaseUrl.TrimEnd('/');
        return $"{baseUrl}/payments/webhooks/{PaymentConnection.ProviderKey(provider)}/{connectionId}";
    }

    public async Task<ResolvedPaymentGateway?> ResolveForOrganizationAsync(
        Guid organizationId,
        string currency,
        CancellationToken cancellationToken = default)
    {
        PaymentConnection? connection = await connectionRepository.GetActiveForOrganizationAsync(
            organizationId,
            currency,
            cancellationToken);

        if (connection is not null)
        {
            return BuildResolved(connection);
        }

        if (options.Value.RequireOrganizerConnection)
        {
            return null;
        }

        return BuildPlatformFallback();
    }

    public async Task<ResolvedPaymentGateway?> ResolveForPaymentAsync(
        Guid? connectionId,
        string provider,
        CancellationToken cancellationToken = default)
    {
        if (connectionId is null)
        {
            return BuildPlatformFallback();
        }

        PaymentConnection? connection = await connectionRepository.GetAsync(connectionId.Value, cancellationToken);
        if (connection is null || connection.Status == PaymentConnectionStatus.Disabled)
        {
            return null;
        }

        return BuildResolved(connection);
    }

    public async Task<GatewayVerificationResult> VerifyCredentialsAsync(
        PaymentConnectionProvider provider,
        PaymentConnectionMode mode,
        string credentialsJson,
        CancellationToken cancellationToken = default)
    {
        switch (provider)
        {
            case PaymentConnectionProvider.Stripe:
            {
                StripeConnectionCredentials? creds = JsonSerializer.Deserialize<StripeConnectionCredentials>(credentialsJson);
                return creds is null
                    ? new GatewayVerificationResult(false, "Invalid Stripe credentials payload.", null)
                    : await StripeDirectGateway.VerifyAsync(mode, creds, cancellationToken);
            }
            case PaymentConnectionProvider.PayOs:
            {
                PayOsCredentials? creds = JsonSerializer.Deserialize<PayOsCredentials>(credentialsJson);
                if (creds is null)
                {
                    return new GatewayVerificationResult(false, "Invalid PayOS credentials payload.", null);
                }

                HttpClient client = httpClientFactory.CreateClient("payos");
                return await PayOsPaymentGateway.VerifyAsync(client, creds, cancellationToken);
            }
            case PaymentConnectionProvider.Fake:
            {
                FakeConnectionCredentials? creds = JsonSerializer.Deserialize<FakeConnectionCredentials>(credentialsJson);
                return creds is null
                    ? new GatewayVerificationResult(false, "Invalid fake credentials payload.", null)
                    : FakeOrganizationGateway.Verify(creds);
            }
            default:
                return new GatewayVerificationResult(false, $"Provider '{provider}' does not have an active adapter yet.", null);
        }
    }

    public async Task<WebhookReadResult> ReadConnectionWebhookAsync(
        Guid connectionId,
        string provider,
        string payload,
        IReadOnlyDictionary<string, string> headers,
        CancellationToken cancellationToken = default)
    {
        PaymentConnection? connection = await connectionRepository.GetAsync(connectionId, cancellationToken);
        if (connection is null || connection.Status == PaymentConnectionStatus.Disabled)
        {
            return new WebhookReadResult(false, null, null);
        }

        string expectedProvider = PaymentConnection.ProviderKey(connection.Provider);
        if (!string.Equals(expectedProvider, provider, StringComparison.OrdinalIgnoreCase))
        {
            return new WebhookReadResult(false, null, null);
        }

        string aad = ICredentialVault.BuildAad(connection.OrganizationId, connection.Id, expectedProvider);
        string credentialsJson = credentialVault.Unprotect(connection.EncryptedCredentials, aad);
        string? previousSecret = connection.HasActivePreviousWebhookSecret(dateTimeProvider.UtcNow)
            ? credentialVault.Unprotect(connection.PreviousWebhookSecretEncrypted!, $"{aad}:webhook-prev")
            : null;

        switch (connection.Provider)
        {
            case PaymentConnectionProvider.Stripe:
            {
                StripeConnectionCredentials creds = JsonSerializer.Deserialize<StripeConnectionCredentials>(credentialsJson)!;
                headers.TryGetValue("Stripe-Signature", out string? signature);
                return StripeDirectGateway.ReadWebhook(payload, signature, creds.WebhookSecret, previousSecret);
            }
            case PaymentConnectionProvider.PayOs:
            {
                PayOsCredentials creds = JsonSerializer.Deserialize<PayOsCredentials>(credentialsJson)!;
                return PayOsPaymentGateway.ReadWebhook(payload, creds.ChecksumKey, previousSecret);
            }
            case PaymentConnectionProvider.Fake:
            {
                FakeConnectionCredentials creds = JsonSerializer.Deserialize<FakeConnectionCredentials>(credentialsJson)!;
                headers.TryGetValue("X-Evently-Signature", out string? signature);
                return FakeOrganizationGateway.ReadWebhook(
                    payload,
                    signature,
                    creds.WebhookSecret,
                    previousSecret,
                    dateTimeProvider.UtcNow);
            }
            default:
                return new WebhookReadResult(false, null, null);
        }
    }

    public async Task<WebhookRegistrationResult> RegisterWebhookAsync(PaymentConnection connection, CancellationToken cancellationToken = default)
    {
        string url = GetWebhookUrl(connection.Provider, connection.Id);
        string aad = ICredentialVault.BuildAad(connection.OrganizationId, connection.Id, PaymentConnection.ProviderKey(connection.Provider));

        switch (connection.Provider)
        {
            case PaymentConnectionProvider.PayOs:
            {
                PayOsCredentials creds = JsonSerializer.Deserialize<PayOsCredentials>(credentialVault.Unprotect(connection.EncryptedCredentials, aad))!;
                return await PayOsPaymentGateway.RegisterWebhookAsync(httpClientFactory.CreateClient("payos"), creds, url, cancellationToken);
            }
            case PaymentConnectionProvider.Fake:
                return new WebhookRegistrationResult(true, "Test Bank · TEST ORGANIZER · ****1234", null);
            default:
                return new WebhookRegistrationResult(false, null, null);
        }
    }

    public ConnectWebhookReadResult ReadStripeConnectWebhook(string payload, string? signatureHeader)
    {
        string secret = options.Value.StripeConnect.WebhookSecret;
        if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(signatureHeader))
        {
            return new ConnectWebhookReadResult(false, null, null, null);
        }

        try
        {
            Stripe.Event stripeEvent = Stripe.EventUtility.ConstructEvent(
                payload,
                signatureHeader,
                secret,
                ConnectWebhookToleranceSeconds,
                throwOnApiVersionMismatch: false);

            string? reference = stripeEvent.Data.Object switch
            {
                Stripe.PaymentIntent intent => intent.Id,
                Stripe.Charge charge => charge.PaymentIntentId,
                Stripe.Refund refund => refund.PaymentIntentId,
                _ => null
            };

            return new ConnectWebhookReadResult(true, stripeEvent.Account, reference, stripeEvent.Type);
        }
        catch (Stripe.StripeException)
        {
            return new ConnectWebhookReadResult(false, null, null, null);
        }
    }

    public async Task MarkConnectionDegradedAsync(
        Guid connectionId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        PaymentConnection? connection = await connectionRepository.GetAsync(connectionId, cancellationToken);
        if (connection is null || connection.Status == PaymentConnectionStatus.NeedsAction)
        {
            return;
        }

        DateTime utcNow = dateTimeProvider.UtcNow;
        connection.MarkNeedsAction(reason, utcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        SellerSnapshot? seller = await sellerStore.GetAsync(connection.OrganizationId, cancellationToken);
        if (seller is not null && !string.IsNullOrWhiteSpace(seller.BillingEmail))
        {
            await emailSender.SendAsync(
                new EmailMessage(
                    seller.BillingEmail,
                    $"Action required: payment gateway '{connection.DisplayLabel}' needs attention",
                    $"Your {PaymentConnection.ProviderKey(connection.Provider)} connection ('{connection.DisplayLabel}') returned an authentication error and was paused: {reason}. Re-verify or rotate its keys in Evently Studio."),
                cancellationToken);
        }
    }

    private ResolvedPaymentGateway BuildResolved(PaymentConnection connection)
    {
        string providerKey = PaymentConnection.ProviderKey(connection.Provider);
        string aad = ICredentialVault.BuildAad(connection.OrganizationId, connection.Id, providerKey);
        string credentialsJson = credentialVault.Unprotect(connection.EncryptedCredentials, aad);

        if (connection.Provider == PaymentConnectionProvider.StripeConnect)
        {
            return BuildConnected(connection);
        }

        IPaymentGateway inner = connection.Provider switch
        {
            PaymentConnectionProvider.Stripe => new StripeDirectGateway(
                JsonSerializer.Deserialize<StripeConnectionCredentials>(credentialsJson)!,
                loggerFactory),
            PaymentConnectionProvider.PayOs => new PayOsPaymentGateway(
                httpClientFactory.CreateClient("payos"),
                JsonSerializer.Deserialize<PayOsCredentials>(credentialsJson)!),
            PaymentConnectionProvider.Fake => new FakeOrganizationGateway(
                serviceProvider.GetRequiredService<FakePaymentGateway>(),
                JsonSerializer.Deserialize<FakeConnectionCredentials>(credentialsJson)!),
            _ => throw new InvalidOperationException($"Unsupported connection provider '{connection.Provider}'.")
        };

        // Key-based connections (PayOS, legacy Stripe keys) cannot split fees: Evently's fee is billed to the seller.
        return new ResolvedPaymentGateway(
            connection.Id,
            providerKey,
            connection.PublishableKey,
            connection.Mode == PaymentConnectionMode.Test,
            DirectToSeller: true,
            AutoSettlesPlatformFee: false,
            new CircuitProtectedGateway(connection.Id, circuitBreaker, inner));
    }

    /// <summary>
    /// A seller's Stripe account connected through Connect: Evently's platform key acts on that account and splits its
    /// fee off each payment. Locally (fake platform gateway) the fake stands in for the connected account.
    /// </summary>
    private ResolvedPaymentGateway BuildConnected(PaymentConnection connection)
    {
        string accountId = connection.ExternalAccountId
            ?? throw new InvalidOperationException($"Connect connection {connection.Id} has no account id.");
        PaymentClientConfiguration clientConfig = serviceProvider.GetRequiredService<IPaymentClientConfigurationProvider>().Get();

        IPaymentGateway inner = serviceProvider.GetService<Stripe.IStripeClient>() is { } platformClient
            ? new StripePaymentGateway(platformClient, loggerFactory.CreateLogger<StripePaymentGateway>(), accountId)
            : serviceProvider.GetRequiredService<FakePaymentGateway>();

        return new ResolvedPaymentGateway(
            connection.Id,
            inner.Provider,
            clientConfig.PublishableKey,
            connection.Mode == PaymentConnectionMode.Test,
            DirectToSeller: true,
            AutoSettlesPlatformFee: true,
            new CircuitProtectedGateway(connection.Id, circuitBreaker, inner),
            accountId);
    }

    private ResolvedPaymentGateway BuildPlatformFallback()
    {
        IPaymentGateway fallback = serviceProvider.GetRequiredService<IPaymentGateway>();
        IPaymentClientConfigurationProvider config = serviceProvider.GetRequiredService<IPaymentClientConfigurationProvider>();
        PaymentClientConfiguration clientConfig = config.Get();

        return new ResolvedPaymentGateway(
            null,
            fallback.Provider,
            clientConfig.PublishableKey,
            clientConfig.TestMode,
            DirectToSeller: false,
            AutoSettlesPlatformFee: true,
            fallback);
    }

    private sealed class CircuitProtectedGateway(
        Guid connectionId,
        ConnectionCircuitBreaker breaker,
        IPaymentGateway inner) : IPaymentGateway
    {
        public string Provider => inner.Provider;

        public bool SupportsRefunds => inner.SupportsRefunds;

        public Task<GatewaySession> OpenSessionAsync(GatewaySessionRequest request, CancellationToken cancellationToken = default) =>
            breaker.ExecuteAsync(connectionId, ct => inner.OpenSessionAsync(request, ct), cancellationToken);

        public Task<GatewayPaymentState> GetStateAsync(string transactionReference, CancellationToken cancellationToken = default) =>
            breaker.ExecuteAsync(connectionId, ct => inner.GetStateAsync(transactionReference, ct), cancellationToken);

        public Task<GatewayPaymentState> CancelAsync(string transactionReference, CancellationToken cancellationToken = default) =>
            breaker.ExecuteAsync(connectionId, ct => inner.CancelAsync(transactionReference, ct), cancellationToken);

        public Task RefundAsync(string transactionReference, decimal amount, string currency, Guid refundId, CancellationToken cancellationToken = default) =>
            breaker.ExecuteAsync(
                connectionId,
                async ct =>
                {
                    await inner.RefundAsync(transactionReference, amount, currency, refundId, ct);
                    return true;
                },
                cancellationToken);
    }
}
