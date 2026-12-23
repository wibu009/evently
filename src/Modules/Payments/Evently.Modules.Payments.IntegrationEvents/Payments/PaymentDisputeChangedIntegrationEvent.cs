using Evently.Common.Application.EventBus;

namespace Evently.Modules.Payments.IntegrationEvents.Payments;

/// <summary>A chargeback was opened or decided. While one is open nothing else may be refunded.</summary>
public sealed class PaymentDisputeChangedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid paymentId,
    Guid orderId,
    bool isOpen) : IntegrationEvent(id, occurredOnUtc)
{
    public Guid PaymentId { get; init; } = paymentId;

    public Guid OrderId { get; init; } = orderId;

    public bool IsOpen { get; init; } = isOpen;
}
