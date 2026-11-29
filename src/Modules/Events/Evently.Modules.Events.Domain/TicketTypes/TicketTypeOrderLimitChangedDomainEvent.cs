using Evently.Common.Domain;

namespace Evently.Modules.Events.Domain.TicketTypes;

public sealed class TicketTypeOrderLimitChangedDomainEvent(Guid ticketTypeId, int maxPerOrder) : DomainEvent
{
    public Guid TicketTypeId { get; init; } = ticketTypeId;

    public int MaxPerOrder { get; init; } = maxPerOrder;
}
