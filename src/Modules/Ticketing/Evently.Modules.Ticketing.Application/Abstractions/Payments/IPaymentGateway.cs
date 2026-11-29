namespace Evently.Modules.Ticketing.Application.Abstractions.Payments;

/// <summary>
/// A card-payment provider. Card details never reach Evently: the customer enters them in
/// the provider's own UI (e.g. Stripe Payment Element) using the client secret of a
/// <see cref="GatewaySession"/>. The server only creates sessions, reads verified outcomes
/// and issues cancellations / refunds — always with amounts taken from the database.
/// </summary>
public interface IPaymentGateway
{
    /// <summary>The provider key stored on every payment (e.g. <c>stripe</c>, <c>fake</c>).</summary>
    string Provider { get; }

    /// <summary>
    /// Creates the provider session for a payment, or resumes the one already created
    /// (idempotent per <see cref="GatewaySessionRequest.PaymentId"/>).
    /// </summary>
    Task<GatewaySession> OpenSessionAsync(GatewaySessionRequest request, CancellationToken cancellationToken = default);

    /// <summary>Reads the authoritative state of a payment directly from the provider.</summary>
    Task<GatewayPaymentState> GetStateAsync(string transactionReference, CancellationToken cancellationToken = default);

    /// <summary>
    /// Makes the session unpayable. Returns the state after the attempt — which can be
    /// <see cref="GatewayPaymentStatus.Succeeded"/> if the customer paid in the meantime.
    /// </summary>
    Task<GatewayPaymentState> CancelAsync(string transactionReference, CancellationToken cancellationToken = default);

    /// <summary>Refunds an amount of a captured payment. Idempotent per <paramref name="refundId"/>.</summary>
    Task RefundAsync(string transactionReference, decimal amount, string currency, Guid refundId, CancellationToken cancellationToken = default);
}

public sealed record GatewaySessionRequest(
    Guid PaymentId,
    Guid OrderId,
    Guid CustomerId,
    string? ExistingTransactionReference,
    decimal Amount,
    string Currency,
    string Description);

public sealed record GatewaySession(string TransactionReference, string ClientSecret, GatewayPaymentState State);

public enum GatewayPaymentStatus
{
    /// <summary>Waiting for the customer (no attempt yet, or ready for another attempt).</summary>
    AwaitingCustomer,

    /// <summary>The provider is still confirming (e.g. 3-D Secure, bank processing).</summary>
    Processing,

    /// <summary>The last attempt was declined; the customer may try again.</summary>
    Declined,

    Succeeded,

    Canceled
}

/// <param name="Status">The provider's state, normalised.</param>
/// <param name="AmountCaptured">Amount captured, in major units, when <see cref="GatewayPaymentStatus.Succeeded"/>.</param>
/// <param name="Currency">ISO currency of the captured amount.</param>
/// <param name="FailureReason">The decline message shown to the customer, if any.</param>
/// <param name="AttemptReference">Provider id of the attempt the decline belongs to (e.g. the charge id).</param>
public sealed record GatewayPaymentState(
    GatewayPaymentStatus Status,
    decimal? AmountCaptured = null,
    string? Currency = null,
    string? FailureReason = null,
    string? AttemptReference = null);

/// <summary>Public, browser-safe payment configuration.</summary>
public sealed record PaymentClientConfiguration(string Provider, string? PublishableKey, bool TestMode);

public interface IPaymentClientConfigurationProvider
{
    PaymentClientConfiguration Get();
}

/// <summary>Verifies and parses provider webhooks. Only a verified signature is ever trusted.</summary>
public interface IPaymentWebhookReader
{
    WebhookReadResult Read(string payload, string? signatureHeader);
}

/// <param name="IsAuthentic">False when the signature is missing, wrong or too old.</param>
/// <param name="TransactionReference">The gateway payment the event is about, if it concerns one.</param>
/// <param name="EventType">Provider event type, for logging.</param>
public sealed record WebhookReadResult(bool IsAuthentic, string? TransactionReference, string? EventType);

/// <summary>Local development only: drives the fake gateway's outcome (never registered with a real gateway).</summary>
public interface IPaymentSimulator
{
    Task<bool> CompleteAsync(string transactionReference, bool approve, CancellationToken cancellationToken = default);
}
