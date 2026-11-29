using Evently.Common.Application.EventBus;

namespace Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;

/// <summary>Tickets were issued for a paid order.</summary>
public sealed class OrderTicketsIssuedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid orderId)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid OrderId { get; init; } = orderId;
}
