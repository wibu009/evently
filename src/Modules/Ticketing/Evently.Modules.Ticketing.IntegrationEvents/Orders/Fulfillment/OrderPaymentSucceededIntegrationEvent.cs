using Evently.Common.Application.EventBus;

namespace Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;

/// <summary>The gateway captured the money for an order (verified server-side).</summary>
public sealed class OrderPaymentSucceededIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid orderId,
    Guid paymentId,
    bool arrivedAfterOrderClosed)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid OrderId { get; init; } = orderId;

    public Guid PaymentId { get; init; } = paymentId;

    /// <summary>True when the order had already expired or been canceled — the money must be refunded.</summary>
    public bool ArrivedAfterOrderClosed { get; init; } = arrivedAfterOrderClosed;
}
