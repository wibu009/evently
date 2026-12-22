#pragma warning disable CA1055 // URLs are returned as strings for Studio and checkout redirects.

using Evently.Modules.Payments.Domain.Payments;

namespace Evently.Modules.Payments.Application.Abstractions.Payments;

public sealed record ResolvedPaymentGateway(
    Guid? ConnectionId,
    string Provider,
    string? PublishableKey,
    bool TestMode,
    bool DirectToSeller,
    bool AutoSettlesPlatformFee,
    IPaymentGateway Gateway,
    string? ConnectedAccountId = null)
{
    public bool SplitsPlatformFee => ConnectedAccountId is not null;
}

public sealed record WebhookRegistrationResult(bool Registered, string? PayoutDestination, string? Error);

public sealed record ConnectWebhookReadResult(bool IsAuthentic, string? AccountId, string? TransactionReference, string? EventType);

public sealed record GatewayVerificationResult(
    bool IsValid,
    string? ErrorMessage,
    string? MerchantFingerprint);

public sealed class GatewayAuthenticationException : Exception
{
    public GatewayAuthenticationException()
    {
    }

    public GatewayAuthenticationException(string message) : base(message)
    {
    }

    public GatewayAuthenticationException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

public sealed class GatewayUnavailableException : Exception
{
    public GatewayUnavailableException()
    {
    }

    public GatewayUnavailableException(string message) : base(message)
    {
    }

    public GatewayUnavailableException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

public interface IPaymentGatewayResolver
{
    bool RequireOrganizerConnection { get; }

    int ConnectionChangeCooldownHours { get; }

    string StorefrontUrl { get; }

    bool IsProviderAvailable(PaymentConnectionProvider provider);

    string GetWebhookUrl(PaymentConnectionProvider provider, Guid connectionId);

    Task<ResolvedPaymentGateway?> ResolveForOrganizationAsync(
        Guid organizationId,
        string currency,
        CancellationToken cancellationToken = default);

    Task<ResolvedPaymentGateway?> ResolveForPaymentAsync(
        Guid? connectionId,
        string provider,
        CancellationToken cancellationToken = default);

    Task<GatewayVerificationResult> VerifyCredentialsAsync(
        PaymentConnectionProvider provider,
        PaymentConnectionMode mode,
        string credentialsJson,
        CancellationToken cancellationToken = default);

    Task<WebhookReadResult> ReadConnectionWebhookAsync(
        Guid connectionId,
        string provider,
        string payload,
        IReadOnlyDictionary<string, string> headers,
        CancellationToken cancellationToken = default);

    Task<WebhookRegistrationResult> RegisterWebhookAsync(PaymentConnection connection, CancellationToken cancellationToken = default);

    ConnectWebhookReadResult ReadStripeConnectWebhook(string payload, string? signatureHeader);

    Task MarkConnectionDegradedAsync(
        Guid connectionId,
        string reason,
        CancellationToken cancellationToken = default);
}
