using Evently.Common.Application.EventBus;

namespace Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;

/// <summary>The customer (or an operator) asked to cancel an order.</summary>
public sealed class OrderCancellationRequestedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid orderId,
    string? reason)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid OrderId { get; init; } = orderId;

    public string? Reason { get; init; } = reason;
}
