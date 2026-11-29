using Evently.Common.Application.EventBus;

namespace Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;

/// <summary>Saga command: issue the tickets of a paid order.</summary>
public sealed class OrderTicketIssuanceRequestedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid orderId)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid OrderId { get; init; } = orderId;
}
