using Evently.Common.Application.EventBus;

namespace Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;

/// <summary>Saga command: refund a captured payment and void the order's tickets.</summary>
public sealed class OrderRefundRequestedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid orderId,
    string? reason)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid OrderId { get; init; } = orderId;

    public string? Reason { get; init; } = reason;
}
