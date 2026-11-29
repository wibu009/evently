#pragma warning disable CA1055 // Webhook URL is returned as a display string for Studio copy-paste.

using Evently.Modules.Ticketing.Domain.Payments;

namespace Evently.Modules.Ticketing.Application.Abstractions.Payments;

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
    /// <summary>The gateway splits Evently's fee off each payment (Stripe Connect): quote it when the order is placed.</summary>
    public bool SplitsPlatformFee => ConnectedAccountId is not null;
}

/// <param name="Registered">The provider accepted Evently's webhook URL (no copy-paste for the seller).</param>
/// <param name="PayoutDestination">Where the money lands, masked (bank, account holder, last digits).</param>
public sealed record WebhookRegistrationResult(bool Registered, string? PayoutDestination, string? Error);

/// <param name="AccountId">The connected account the event is about (Stripe <c>event.account</c>).</param>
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

/// <summary>
/// Resolves the active payment gateway for an organization or an existing payment, isolates
/// provider failures per connection, and performs live credential dry-run verification.
/// </summary>
public interface IPaymentGatewayResolver
{
    bool RequireOrganizerConnection { get; }

    int ConnectionChangeCooldownHours { get; }

    /// <summary>Whether organizers may connect this provider here (the fake gateway only exists in Development).</summary>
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

    /// <summary>Registers Evently's webhook URL with the provider itself where it allows it (PayOS confirm-webhook).</summary>
    Task<WebhookRegistrationResult> RegisterWebhookAsync(PaymentConnection connection, CancellationToken cancellationToken = default);

    /// <summary>Verifies a Stripe Connect platform webhook (events of all connected accounts).</summary>
    ConnectWebhookReadResult ReadStripeConnectWebhook(string payload, string? signatureHeader);

    Task MarkConnectionDegradedAsync(
        Guid connectionId,
        string reason,
        CancellationToken cancellationToken = default);
}
