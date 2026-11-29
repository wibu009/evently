using Evently.Common.Domain;

namespace Evently.Modules.Ticketing.Domain.Payments;

public sealed class PaymentPartiallyRefundedDomainEvent(
    Guid paymentId,
    Guid refundId,
    string provider,
    string transactionReference,
    string currency,
    decimal refundAmount,
    Guid? paymentConnectionId = null) : DomainEvent
{
    public Guid PaymentId { get; init; } = paymentId;

    /// <summary>Unique per refund; the gateway idempotency key is derived from it.</summary>
    public Guid RefundId { get; init; } = refundId;

    public string Provider { get; init; } = provider;

    public string TransactionReference { get; init; } = transactionReference;

    public string Currency { get; init; } = currency;

    public decimal RefundAmount { get; init; } = refundAmount;

    public Guid? PaymentConnectionId { get; init; } = paymentConnectionId;
}
