using Evently.Common.Application.EventBus;

namespace Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;

/// <summary>An unpaid order was closed and its stock released.</summary>
public sealed class OrderReleasedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid orderId,
    string outcome)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid OrderId { get; init; } = orderId;

    /// <summary><c>Expired</c> or <c>Canceled</c>.</summary>
    public string Outcome { get; init; } = outcome;
}
