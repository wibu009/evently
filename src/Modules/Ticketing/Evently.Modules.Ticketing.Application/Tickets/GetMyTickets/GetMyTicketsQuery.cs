using Evently.Common.Application.Messaging;

namespace Evently.Modules.Ticketing.Application.Tickets.GetMyTickets;

/// <summary>Tickets the customer holds right now: bought ones and ones accepted from friends; given-away ones are gone.</summary>
public sealed record GetMyTicketsQuery(Guid CustomerId) : IQuery<IReadOnlyList<MyTicketResponse>>;

/// <param name="Code">Null while it is too early to show it: see <c>CodeVisibleFromUtc</c>.</param>
public sealed record MyTicketResponse(
    Guid Id,
    Guid OrderId,
    Guid EventId,
    Guid TicketTypeId,
    string? Code,
    DateTime CodeVisibleFromUtc,
    DateTime CreatedAtUtc,
    bool Archived,
    bool TransferPending,
    bool ReceivedByTransfer);
