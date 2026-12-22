namespace Evently.Modules.Ticketing.Application.Tickets.GetTicket;

/// <param name="Code">Null while it is too early to show it to the holder: see <c>CodeVisibleFromUtc</c>.</param>
public sealed record TicketResponse(
    Guid Id,
    Guid CustomerId,
    Guid OrderId,
    Guid EventId,
    Guid TicketTypeId,
    string? Code,
    DateTime CodeVisibleFromUtc,
    DateTime CreatedAtUtc);