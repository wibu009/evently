using Evently.Modules.Payments.Domain.Payments;
#pragma warning disable CA1054, CA1056 // Gateway redirect URLs are transported as validated strings by design.

namespace Evently.Modules.Payments.Application.Abstractions.Payments;

public interface IPaymentGateway
{
    string Provider { get; }

    Task<GatewaySession> OpenSessionAsync(GatewaySessionRequest request, CancellationToken cancellationToken = default);

    Task<GatewayPaymentState> GetStateAsync(string transactionReference, CancellationToken cancellationToken = default);

    Task<GatewayPaymentState> CancelAsync(string transactionReference, CancellationToken cancellationToken = default);

    bool SupportsRefunds => true;

    /// <summary>Sends money back. Repeating a call with the same <paramref name="refundId"/> never pays twice.</summary>
    Task<GatewayRefundResult> RefundAsync(string transactionReference, decimal amount, string currency, Guid refundId, CancellationToken cancellationToken = default);

    /// <summary>What the gateway knows about money that went back: every refund, wherever it was made, and the latest dispute.</summary>
    Task<GatewayMoneyBack> GetMoneyBackAsync(string transactionReference, CancellationToken cancellationToken = default) =>
        Task.FromResult(GatewayMoneyBack.None);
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

public enum GatewayRefundOutcome
{
    /// <summary>Taken by the gateway; it may still be on its way.</summary>
    Accepted = 0,

    /// <summary>Not taken now (for example an empty balance): worth another try.</summary>
    Refused = 1,

    /// <summary>The gateway tried and cannot reach the buyer: repeating it is pointless.</summary>
    Failed = 2
}

public sealed record GatewayRefundResult(GatewayRefundOutcome Outcome, string? Reference = null, string? Reason = null);

/// <param name="RefundId">Evently's own refund id, or null for a refund made outside Evently.</param>
public sealed record GatewayRefundRecord(string Reference, Guid? RefundId, decimal Amount, bool Failed, string? FailureReason = null);

public sealed record GatewayDispute(string Reference, PaymentDisputeStatus Status, decimal Amount);

public sealed record GatewayMoneyBack(IReadOnlyList<GatewayRefundRecord> Refunds, GatewayDispute? Dispute)
{
    public static readonly GatewayMoneyBack None = new([], null);
}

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
