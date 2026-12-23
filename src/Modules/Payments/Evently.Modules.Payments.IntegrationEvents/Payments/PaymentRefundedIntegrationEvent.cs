using Evently.Common.Application.EventBus;

namespace Evently.Modules.Payments.IntegrationEvents.Payments;

public sealed class PaymentRefundedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid paymentId,
    Guid orderId,
    Guid organizationId,
    Guid refundId,
    decimal refundAmount,
    decimal totalAmountRefunded,
    decimal paymentAmount,
    string currency,
    Guid? paymentConnectionId,
    decimal? platformFeeCollected,
    bool isFullyRefunded,
    DateTime refundedAtUtc,
    int refundStatus = 0,
    int refundSource = 0) : IntegrationEvent(id, occurredOnUtc)
{
    public Guid PaymentId { get; init; } = paymentId;

    public Guid OrderId { get; init; } = orderId;

    public Guid OrganizationId { get; init; } = organizationId;

    public Guid RefundId { get; init; } = refundId;

    public decimal RefundAmount { get; init; } = refundAmount;

    public decimal TotalAmountRefunded { get; init; } = totalAmountRefunded;

    public decimal PaymentAmount { get; init; } = paymentAmount;

    public string Currency { get; init; } = currency;

    public Guid? PaymentConnectionId { get; init; } = paymentConnectionId;

    public decimal? PlatformFeeCollected { get; init; } = platformFeeCollected;

    public bool IsFullyRefunded { get; init; } = isFullyRefunded;

    public DateTime RefundedAtUtc { get; init; } = refundedAtUtc;

    /// <summary>Where the money is: a <see cref="PaymentRefundState"/> value, 0 in messages from before it existed (sent).</summary>
    public int RefundStatus { get; init; } = refundStatus;

    /// <summary>0: refunded through Evently; otherwise a <see cref="PaymentRefundState"/> source.</summary>
    public int RefundSource { get; init; } = refundSource;
}
