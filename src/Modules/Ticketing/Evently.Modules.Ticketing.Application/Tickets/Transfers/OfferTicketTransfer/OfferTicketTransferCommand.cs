using Evently.Common.Application.Messaging;

namespace Evently.Modules.Ticketing.Application.Tickets.Transfers.OfferTicketTransfer;

/// <param name="HolderVerifiedEmail">The holder's verified email from the token (security notices go there).</param>
public sealed record OfferTicketTransferCommand(
    Guid TicketId,
    Guid CustomerId,
    string? HolderVerifiedEmail,
    string RecipientEmail,
    string? Message) : ICommand<Guid>;
