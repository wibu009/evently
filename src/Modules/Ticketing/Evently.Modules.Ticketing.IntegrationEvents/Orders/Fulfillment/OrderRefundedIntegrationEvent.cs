using Evently.Common.Application.EventBus;

namespace Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;

/// <summary>The order's payment was refunded (the gateway refund is dispatched through the outbox).</summary>
public sealed class OrderRefundedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid orderId)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid OrderId { get; init; } = orderId;
}
