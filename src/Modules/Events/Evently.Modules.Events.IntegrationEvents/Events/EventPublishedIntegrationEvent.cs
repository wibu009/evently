using Evently.Common.Application.EventBus;
using Evently.Modules.Events.IntegrationEvents.TicketTypes;

namespace Evently.Modules.Events.IntegrationEvents.Events;

public sealed class EventPublishedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid eventId,
    Guid organizationId,
    string title,
    string description,
    string location,
    DateTime startAtUtc,
    DateTime? endAtUtc,
    List<TicketTypeModel> ticketTypes)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid EventId { get; init; } = eventId;

    /// <summary>Tenant owning the event; consumers scope organizer operations by it.</summary>
    public Guid OrganizationId { get; init; } = organizationId;
    public string Title { get; init; } = title;
    public string Description { get; init; } = description;
    public string Location { get; init; } = location;
    public DateTime StartAtUtc { get; init; } = startAtUtc;
    public DateTime? EndAtUtc { get; init; } = endAtUtc;
    public List<TicketTypeModel> TicketTypes { get; init; } = ticketTypes;

    /// <summary>Flagged by screening: sales stay closed until <see cref="EventReviewClearedIntegrationEvent"/>.</summary>
    public bool SalesHeldForReview { get; init; }

    /// <summary>A value of the shared refund policy enum. Messages from before it existed mean "until 1 day before" (4).</summary>
    public int RefundPolicy { get; init; } = 4;
}
