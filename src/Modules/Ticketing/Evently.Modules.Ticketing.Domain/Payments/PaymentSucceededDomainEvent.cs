using Evently.Common.Domain;

namespace Evently.Modules.Ticketing.Domain.Payments;

public sealed class PaymentSucceededDomainEvent(
    Guid paymentId,
    Guid orderId,
    string transactionReference,
    decimal amount,
    string currency,
    bool arrivedAfterOrderClosed) : DomainEvent
{
    public Guid PaymentId { get; init; } = paymentId;

    public Guid OrderId { get; init; } = orderId;

    public string TransactionReference { get; init; } = transactionReference;

    public decimal Amount { get; init; } = amount;

    public string Currency { get; init; } = currency;

    /// <summary>True when the money was captured after the order had already expired or been canceled.</summary>
    public bool ArrivedAfterOrderClosed { get; init; } = arrivedAfterOrderClosed;
}
