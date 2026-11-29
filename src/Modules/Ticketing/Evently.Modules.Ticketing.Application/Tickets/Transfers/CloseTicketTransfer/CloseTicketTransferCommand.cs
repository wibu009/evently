using Evently.Common.Application.Messaging;

namespace Evently.Modules.Ticketing.Application.Tickets.Transfers.CloseTicketTransfer;

public enum CloseTransferAction
{
    /// <summary>The holder takes the offer back.</summary>
    Cancel,

    /// <summary>The recipient says no.</summary>
    Decline
}

public sealed record CloseTicketTransferCommand(Guid TransferId, Guid CustomerId, string? VerifiedEmail, CloseTransferAction Action) : ICommand;
