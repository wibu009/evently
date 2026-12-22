using Evently.Common.Application.EventBus;

namespace Evently.Modules.Payments.IntegrationEvents.Payments;

public sealed class PaymentSucceededIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid paymentId,
    Guid orderId,
    Guid organizationId,
    string provider,
    Guid? paymentConnectionId,
    string transactionReference,
    decimal amount,
    decimal? platformFeeCollected,
    string currency,
    DateTime paidAtUtc) : IntegrationEvent(id, occurredOnUtc)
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
}
