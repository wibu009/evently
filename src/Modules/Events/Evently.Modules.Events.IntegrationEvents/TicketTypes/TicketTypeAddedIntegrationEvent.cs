using Evently.Common.Application.EventBus;

namespace Evently.Modules.Events.IntegrationEvents.TicketTypes;

/// <summary>A tier was added to an event that is already on sale. Tiers of a draft travel with its publication.</summary>
public sealed class TicketTypeAddedIntegrationEvent(Guid id, DateTime occurredOnUtc, TicketTypeModel ticketType)
    : IntegrationEvent(id, occurredOnUtc)
{
    public TicketTypeModel TicketType { get; init; } = ticketType;
}
