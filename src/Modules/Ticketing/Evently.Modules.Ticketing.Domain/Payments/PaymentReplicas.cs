#pragma warning disable CA1054, CA1056 // Hosted checkout URLs are EF-mapped validated strings by design.

namespace Evently.Modules.Ticketing.Domain.Payments;

/// <summary>
/// Read-only replica of a payment owned by the Payments module. Projected from
/// <c>Payments.IntegrationEvents</c> and seeded initially on checkout so existing
/// SQL queries (orders, receipts, tax/transaction evidence) continue to read locally.
/// </summary>
public sealed class OrderPaymentReplica
{
    public Guid Id { get; private set; }

    public Guid OrderId { get; private set; }

    public string Provider { get; private set; } = string.Empty;

    public Guid? PaymentConnectionId { get; private set; }

    public string? TransactionReference { get; private set; }

    public string? CheckoutUrl { get; private set; }

    public string? QrCodeData { get; private set; }

    public decimal Amount { get; private set; }

    public decimal? PlatformFeeCollected { get; private set; }

    public string Currency { get; private set; } = string.Empty;

    public PaymentStatus Status { get; private set; }

    public decimal? AmountRefunded { get; private set; } = decimal.Zero;

    public string? FailureReason { get; private set; }

    public string? LastFailedAttemptReference { get; private set; }

    public int FailedAttempts { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? PaidAtUtc { get; private set; }

    public DateTime? CanceledAtUtc { get; private set; }

    public DateTime? RefundedAtUtc { get; private set; }

    /// <summary>The buyer's bank is deciding on a chargeback: nobody refunds until it has.</summary>
    public bool DisputeOpen { get; private set; }

    public bool IsFullyRefunded => AmountRefunded >= Amount;

    public decimal RefundableAmount => Status == PaymentStatus.Succeeded ? Amount - (AmountRefunded ?? decimal.Zero) : decimal.Zero;
}

/// <summary>
/// Lightweight replica of an organization's active payment gateway connection (Payments module)
/// so checkout can determine provider/fee-splitting locally without synchronous gateway calls.
/// </summary>
public sealed class PaymentConnectionReplica
{
    public Guid Id { get; private set; }

    public Guid OrganizationId { get; private set; }

    public string Provider { get; private set; } = string.Empty;

    public int Mode { get; private set; }

    public int Status { get; private set; }

    public string SupportedCurrencies { get; private set; } = string.Empty;

    public bool SplitsPlatformFee { get; private set; }

    /// <summary>Orders may use the connection from this moment on. Null: not usable.</summary>
    public DateTime? ActiveFromUtc { get; private set; }

    public DateTime ChangedAtUtc { get; private set; }

    public bool SupportsCurrency(string currency)
    {
        if (string.IsNullOrWhiteSpace(currency))
        {
            return false;
        }

        string target = currency.Trim().ToUpperInvariant();
        return SupportedCurrencies
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Contains(target, StringComparer.OrdinalIgnoreCase);
    }
}

public interface IOrderPaymentReplicaStore
{
    Task UpsertPendingAsync(
        Guid paymentId,
        Guid orderId,
        string provider,
        Guid? paymentConnectionId,
        decimal amount,
        decimal? platformFeeCollected,
        string currency,
        DateTime createdAtUtc,
        CancellationToken cancellationToken);

    Task MarkSucceededAsync(
        Guid paymentId,
        Guid orderId,
        string provider,
        Guid? paymentConnectionId,
        string transactionReference,
        decimal amount,
        decimal? platformFeeCollected,
        string currency,
        DateTime paidAtUtc,
        CancellationToken cancellationToken);

    Task RecordAttemptFailedAsync(
        Guid paymentId,
        Guid orderId,
        string failureReason,
        int failedAttempts,
        CancellationToken cancellationToken);

    Task ApplyRefundAsync(
        Guid paymentId,
        Guid orderId,
        decimal totalAmountRefunded,
        bool isFullyRefunded,
        DateTime refundedAtUtc,
        CancellationToken cancellationToken);

    Task ApplyDisputeAsync(Guid paymentId, bool isOpen, CancellationToken cancellationToken);

    Task MarkCanceledAsync(
        Guid paymentId,
        Guid orderId,
        DateTime canceledAtUtc,
        CancellationToken cancellationToken);

    Task<OrderPaymentReplica?> GetAsync(Guid paymentId, CancellationToken cancellationToken = default);

    Task<OrderPaymentReplica?> GetForOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrderPaymentReplica>> GetForEventAsync(Guid eventId, CancellationToken cancellationToken = default);
}

public interface IPaymentConnectionReplicaStore
{
    Task ApplyAsync(
        Guid connectionId,
        Guid organizationId,
        string provider,
        int mode,
        int status,
        string supportedCurrencies,
        bool splitsPlatformFee,
        DateTime? activeFromUtc,
        DateTime changedAtUtc,
        CancellationToken cancellationToken);

    Task<PaymentConnectionReplica?> GetActiveForOrganizationAsync(
        Guid organizationId,
        string currency,
        DateTime utcNow,
        CancellationToken cancellationToken = default);
}
