using Evently.Common.Application.EventBus;

namespace Evently.Modules.Payments.IntegrationEvents.Payments;

/// <summary>Where the money of an already announced refund is now (values of <see cref="PaymentRefundState"/>).</summary>
public sealed class PaymentRefundStatusChangedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid refundId,
    Guid paymentId,
    Guid orderId,
    int status) : IntegrationEvent(id, occurredOnUtc)
{
    public Guid RefundId { get; init; } = refundId;

    public Guid PaymentId { get; init; } = paymentId;

    public Guid OrderId { get; init; } = orderId;

    public int Status { get; init; } = status;
}

/// <summary>The contract values of a refund's status and source.</summary>
public static class PaymentRefundState
{
    /// <summary>Sent by the gateway. Also what messages from before the field existed read as (0).</summary>
    public const int Sent = 1;

    public const int SellerMustPay = 2;

    public const int SellerPaid = 3;

    public const int FromProvider = 1;

    public const int FromDispute = 2;
}
