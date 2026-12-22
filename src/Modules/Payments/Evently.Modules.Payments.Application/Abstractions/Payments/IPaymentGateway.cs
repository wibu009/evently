#pragma warning disable CA1054, CA1056 // Gateway redirect URLs are transported as validated strings by design.

namespace Evently.Modules.Payments.Application.Abstractions.Payments;

public interface IPaymentGateway
{
    string Provider { get; }

    Task<GatewaySession> OpenSessionAsync(GatewaySessionRequest request, CancellationToken cancellationToken = default);

    Task<GatewayPaymentState> GetStateAsync(string transactionReference, CancellationToken cancellationToken = default);

    Task<GatewayPaymentState> CancelAsync(string transactionReference, CancellationToken cancellationToken = default);

    bool SupportsRefunds => true;

    Task RefundAsync(string transactionReference, decimal amount, string currency, Guid refundId, CancellationToken cancellationToken = default);
}

public sealed record GatewaySessionRequest(
    Guid PaymentId,
    Guid OrderId,
    Guid CustomerId,
    string? ExistingTransactionReference,
    decimal Amount,
    string Currency,
    string Description,
    string? ReturnUrl = null,
    string? CancelUrl = null,
    decimal PlatformFee = 0);

public sealed record GatewaySession(
    string TransactionReference,
    string ClientSecret,
    GatewayPaymentState State,
    string? CheckoutUrl = null,
    string? QrCodeData = null);

public enum GatewayPaymentStatus
{
    AwaitingCustomer,
    Processing,
    Declined,
    Succeeded,
    Canceled
}

public sealed record GatewayPaymentState(
    GatewayPaymentStatus Status,
    decimal? AmountCaptured = null,
    string? Currency = null,
    string? FailureReason = null,
    string? AttemptReference = null);

public sealed record PaymentClientConfiguration(string Provider, string? PublishableKey, bool TestMode);

public interface IPaymentClientConfigurationProvider
{
    PaymentClientConfiguration Get();
}

public interface IPaymentWebhookReader
{
    WebhookReadResult Read(string payload, string? signatureHeader);
}

public sealed record WebhookReadResult(bool IsAuthentic, string? TransactionReference, string? EventType);

public interface IPaymentSimulator
{
    Task<bool> CompleteAsync(string transactionReference, bool approve, CancellationToken cancellationToken = default);
}
