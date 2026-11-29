using Evently.Common.Application.Messaging;
using Evently.Modules.Ticketing.Application.Tickets.GetTicket;

namespace Evently.Modules.Ticketing.Application.Tickets.GetTicketsForOrder;

/// <summary>
/// Tickets of an order. With <paramref name="CustomerId"/> only the tickets the customer
/// currently holds are returned (a transferred ticket leaves the buyer's view).
/// </summary>
public sealed record GetTicketsForOrderQuery(Guid OrderId, Guid? CustomerId = null) : IQuery<IReadOnlyList<TicketResponse>>;
