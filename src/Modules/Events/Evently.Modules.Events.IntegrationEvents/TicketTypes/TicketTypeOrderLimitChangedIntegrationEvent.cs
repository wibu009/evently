using Evently.Common.Application.EventBus;

namespace Evently.Modules.Events.IntegrationEvents.TicketTypes;

/// <summary>The organizer changed how many tickets of a tier one order may hold.</summary>
public sealed class TicketTypeOrderLimitChangedIntegrationEvent(Guid id, DateTime occurredOnUtc, Guid ticketTypeId, int maxPerOrder)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid TicketTypeId { get; init; } = ticketTypeId;

    public int MaxPerOrder { get; init; } = maxPerOrder;
}
