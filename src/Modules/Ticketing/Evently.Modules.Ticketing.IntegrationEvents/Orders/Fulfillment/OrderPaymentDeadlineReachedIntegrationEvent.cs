using Evently.Common.Application.EventBus;

namespace Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;

/// <summary>The payment window of a still-pending order has passed.</summary>
public sealed class OrderPaymentDeadlineReachedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid orderId)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid OrderId { get; init; } = orderId;
}
