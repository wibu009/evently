using Evently.Common.Domain;

namespace Evently.Modules.Payments.Domain.Payments;

public sealed class PaymentCanceledDomainEvent(Guid paymentId, Guid orderId, DateTime canceledAtUtc) : DomainEvent
{
    public Guid PaymentId { get; init; } = paymentId;

    public Guid OrderId { get; init; } = orderId;

    public DateTime CanceledAtUtc { get; init; } = canceledAtUtc;
}
