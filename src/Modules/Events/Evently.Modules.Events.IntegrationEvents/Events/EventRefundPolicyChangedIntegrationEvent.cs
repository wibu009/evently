using Evently.Common.Application.EventBus;

namespace Evently.Modules.Events.IntegrationEvents.Events;

/// <summary>A published event became more generous with refunds (values of the shared refund policy enum).</summary>
public sealed class EventRefundPolicyChangedIntegrationEvent(Guid id, DateTime occurredOnUtc, Guid eventId, int refundPolicy)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid EventId { get; init; } = eventId;

    public int RefundPolicy { get; init; } = refundPolicy;
}
