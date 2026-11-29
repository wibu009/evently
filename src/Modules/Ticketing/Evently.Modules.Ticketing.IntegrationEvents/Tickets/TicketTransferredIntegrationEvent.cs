using Evently.Common.Application.EventBus;

namespace Evently.Modules.Ticketing.IntegrationEvents.Tickets;

public sealed class TicketTransferredIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid ticketId,
    string previousCode,
    string code,
    Guid fromCustomerId,
    Guid toCustomerId)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid TicketId { get; init; } = ticketId;

    public string PreviousCode { get; init; } = previousCode;
    public string Code { get; init; } = code;

    public Guid FromCustomerId { get; init; } = fromCustomerId;

    public Guid ToCustomerId { get; init; } = toCustomerId;
}
