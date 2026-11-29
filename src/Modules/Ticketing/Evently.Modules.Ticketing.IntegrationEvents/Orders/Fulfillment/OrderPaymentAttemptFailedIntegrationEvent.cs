using Evently.Common.Application.EventBus;

namespace Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;

/// <summary>A payment attempt was declined. The order stays open until its deadline.</summary>
public sealed class OrderPaymentAttemptFailedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid orderId,
    Guid paymentId,
    string reason,
    int attempts)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid OrderId { get; init; } = orderId;

    public Guid PaymentId { get; init; } = paymentId;

    public string Reason { get; init; } = reason;

    public int Attempts { get; init; } = attempts;
}
