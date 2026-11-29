using Evently.Common.Application.EventBus;

namespace Evently.Modules.Ticketing.IntegrationEvents.Events;

/// <summary>Tickets of an event were sold (positive) or fully refunded (negative). Feeds "hot" and "selling fast" in discovery.</summary>
public sealed class EventTicketsSoldIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid eventId,
    decimal quantity) : IntegrationEvent(id, occurredOnUtc)
{
    public Guid EventId { get; init; } = eventId;

    public decimal Quantity { get; init; } = quantity;
}
