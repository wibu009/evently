using Evently.Common.Application.EventBus;

namespace Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;

/// <summary>Saga command: close an unpaid order (cancel the gateway session, release stock).</summary>
public sealed class OrderReleaseRequestedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid orderId,
    string kind,
    string? reason)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid OrderId { get; init; } = orderId;

    /// <summary><c>Expire</c> or <c>Cancel</c>.</summary>
    public string Kind { get; init; } = kind;

    public string? Reason { get; init; } = reason;
}
