using Evently.Common.Domain;

namespace Evently.Modules.Payments.Domain.Payments;

public sealed class PaymentAttemptFailedDomainEvent(Guid paymentId, Guid orderId, string reason, int attempts) : DomainEvent
{
    public Guid PaymentId { get; init; } = paymentId;

    public Guid OrderId { get; init; } = orderId;

    public string Reason { get; init; } = reason;

    public int Attempts { get; init; } = attempts;
}
