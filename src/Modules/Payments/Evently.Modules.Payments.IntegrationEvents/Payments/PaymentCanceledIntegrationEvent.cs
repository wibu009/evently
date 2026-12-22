using Evently.Common.Application.EventBus;

namespace Evently.Modules.Payments.IntegrationEvents.Payments;

public sealed class PaymentCanceledIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid paymentId,
    Guid orderId,
    DateTime canceledAtUtc) : IntegrationEvent(id, occurredOnUtc)
{
    public Guid PaymentId { get; init; } = paymentId;

    public Guid OrderId { get; init; } = orderId;

    public DateTime CanceledAtUtc { get; init; } = canceledAtUtc;
}
