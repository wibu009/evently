using Evently.Common.Domain;

namespace Evently.Modules.Payments.Domain.Payments;

public sealed class PaymentPartiallyRefundedDomainEvent(
    Guid paymentId,
    Guid orderId,
    Guid organizationId,
    Guid refundId,
    string provider,
    string transactionReference,
    string currency,
    decimal refundAmount,
    decimal totalAmountRefunded,
    decimal paymentAmount,
    DateTime refundedAtUtc,
    Guid? paymentConnectionId = null,
    decimal? platformFeeCollected = null) : DomainEvent
{
    public Guid PaymentId { get; init; } = paymentId;

    public Guid OrderId { get; init; } = orderId;

    public Guid OrganizationId { get; init; } = organizationId;

    /// <summary>Unique per refund; the gateway idempotency key is derived from it.</summary>
    public Guid RefundId { get; init; } = refundId;

    public string Provider { get; init; } = provider;

    public string TransactionReference { get; init; } = transactionReference;

    public string Currency { get; init; } = currency;

    public decimal RefundAmount { get; init; } = refundAmount;

    public decimal TotalAmountRefunded { get; init; } = totalAmountRefunded;

    public decimal PaymentAmount { get; init; } = paymentAmount;

    public DateTime RefundedAtUtc { get; init; } = refundedAtUtc;

    public Guid? PaymentConnectionId { get; init; } = paymentConnectionId;

    public decimal? PlatformFeeCollected { get; init; } = platformFeeCollected;
}
