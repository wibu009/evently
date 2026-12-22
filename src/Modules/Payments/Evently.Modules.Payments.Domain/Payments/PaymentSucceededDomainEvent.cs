using Evently.Common.Domain;

namespace Evently.Modules.Payments.Domain.Payments;

public sealed class PaymentSucceededDomainEvent(
    Guid paymentId,
    Guid orderId,
    Guid organizationId,
    string provider,
    Guid? paymentConnectionId,
    string transactionReference,
    decimal amount,
    decimal? platformFeeCollected,
    string currency,
    DateTime paidAtUtc,
    bool arrivedLate = false) : DomainEvent
{
    public Guid PaymentId { get; init; } = paymentId;

    public Guid OrderId { get; init; } = orderId;

    public Guid OrganizationId { get; init; } = organizationId;

    public string Provider { get; init; } = provider;

    public Guid? PaymentConnectionId { get; init; } = paymentConnectionId;

    public string TransactionReference { get; init; } = transactionReference;

    public decimal Amount { get; init; } = amount;

    public decimal? PlatformFeeCollected { get; init; } = platformFeeCollected;

    public string Currency { get; init; } = currency;

    public DateTime PaidAtUtc { get; init; } = paidAtUtc;

    /// <summary>True when the money arrived after the order had already timed out or been canceled.</summary>
    public bool ArrivedLate { get; init; } = arrivedLate;
}
