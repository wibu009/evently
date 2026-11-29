using Evently.Common.Application.Messaging;

namespace Evently.Modules.Ticketing.Application.Tickets.GetTicket;

public sealed record GetTicketQuery(Guid TicketId, Guid? CustomerId = null) : IQuery<TicketResponse>;
