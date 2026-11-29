using Evently.Common.Application.Messaging;

namespace Evently.Modules.Ticketing.Application.Tickets.Transfers.GetMyTransfers;

/// <summary>Transfers the caller sent, and those addressed to the caller's verified email.</summary>
public sealed record GetMyTransfersQuery(Guid CustomerId, string? VerifiedEmail) : IQuery<IReadOnlyList<TicketTransferResponse>>;

public sealed record TicketTransferResponse(
    Guid Id,
    Guid TicketId,
    Guid EventId,
    string EventTitle,
    DateTime EventStartsAtUtc,
    string TicketTypeName,
    string Direction,
    string FromName,
    string RecipientEmail,
    string Status,
    string? Message,
    DateTime CreatedAtUtc,
    DateTime ExpiresAtUtc,
    DateTime? CompletedAtUtc);
