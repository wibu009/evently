using Evently.Common.Domain;
using Evently.Common.Domain.Refunds;

namespace Evently.Modules.Events.Domain.Events;

public sealed class EventRefundPolicyChangedDomainEvent(Guid eventId, RefundPolicy refundPolicy) : DomainEvent
{
    public Guid EventId { get; init; } = eventId;

    public RefundPolicy RefundPolicy { get; init; } = refundPolicy;
}
