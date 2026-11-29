using Evently.Common.Application.Messaging;

namespace Evently.Modules.Ticketing.Application.Tickets.Transfers.AcceptTicketTransfer;

/// <param name="VerifiedEmail">Must equal the address the ticket was offered to.</param>
public sealed record AcceptTicketTransferCommand(Guid TransferId, Guid CustomerId, string? VerifiedEmail) : ICommand;
