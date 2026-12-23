using Evently.Common.Domain;

namespace Evently.Modules.Payments.Domain.Payments;

/// <summary>A chargeback: the buyer asked their bank for the money instead of the seller.</summary>
public enum PaymentDisputeStatus
{
    None = 0,
    Open = 1,
    Won = 2,
    Lost = 3
}

public sealed class PaymentDisputeChangedDomainEvent(Guid paymentId, PaymentDisputeStatus status, DateTime changedAtUtc) : DomainEvent
{
    public Guid PaymentId { get; init; } = paymentId;

    public PaymentDisputeStatus Status { get; init; } = status;

    public DateTime ChangedAtUtc { get; init; } = changedAtUtc;
}
