using Evently.Common.Domain;
using Evently.Modules.Ticketing.Domain.Customers;

namespace Evently.Modules.Ticketing.Domain.Tickets;

public enum TicketTransferStatus
{
    Pending = 0,
    Accepted = 1,
    Declined = 2,
    Canceled = 3,
    Expired = 4
}

/// <summary>
/// A ticket handed to someone else, in two steps so it cannot be taken without both people:
/// <list type="number">
/// <item>The holder offers it to an email address (with a second factor, enforced at the API).
/// The ticket stays theirs and keeps working; both people are notified.</item>
/// <item>The recipient signs in with that <b>verified</b> email and accepts. Only then does the
/// ticket move, and its code is rotated so a screenshot of the old QR is worthless.</item>
/// </list>
/// The holder can cancel until then; offers expire on their own (48 h, or earlier when the event
/// is about to start).
/// </summary>
public sealed class TicketTransfer : Entity
{
    public const int MaxMessageLength = 280;

    private TicketTransfer()
    {
    }

    public Guid Id { get; private init; }

    public Guid TicketId { get; private init; }

    public Guid EventId { get; private init; }

    public Guid FromCustomerId { get; private init; }

    public string RecipientEmail { get; private init; }

    public Guid? ToCustomerId { get; private set; }

    public string? Message { get; private init; }

    public TicketTransferStatus Status { get; private set; }

    public DateTime CreatedAtUtc { get; private init; }

    public DateTime ExpiresAtUtc { get; private init; }

    public DateTime? CompletedAtUtc { get; private set; }

    public static Result<TicketTransfer> Offer(
        Ticket ticket,
        string holderEmail,
        string recipientEmail,
        string? message,
        DateTime eventStartsAtUtc,
        DateTime utcNow,
        TimeSpan offerLifetime,
        TimeSpan lockBeforeStart)
    {
        string recipient = NormalizeEmail(recipientEmail);
        DateTime lockAt = eventStartsAtUtc - lockBeforeStart;

        if (ticket.Archived)
        {
            return Result.Failure<TicketTransfer>(TicketErrors.CannotTransferArchivedTicket);
        }

        if (utcNow >= lockAt)
        {
            return Result.Failure<TicketTransfer>(TicketTransferErrors.Locked);
        }

        if (!recipient.Contains('@', StringComparison.Ordinal) || recipient.Length > 254)
        {
            return Result.Failure<TicketTransfer>(TicketTransferErrors.InvalidRecipient);
        }

        if (recipient == NormalizeEmail(holderEmail))
        {
            return Result.Failure<TicketTransfer>(TicketTransferErrors.CannotTransferToYourself);
        }

        if (message is { Length: > MaxMessageLength })
        {
            return Result.Failure<TicketTransfer>(TicketTransferErrors.MessageTooLong(MaxMessageLength));
        }

        var transfer = new TicketTransfer
        {
            Id = Guid.CreateVersion7(),
            TicketId = ticket.Id,
            EventId = ticket.EventId,
            FromCustomerId = ticket.CustomerId,
            RecipientEmail = recipient,
            Message = string.IsNullOrWhiteSpace(message) ? null : message.Trim(),
            Status = TicketTransferStatus.Pending,
            CreatedAtUtc = utcNow,
            ExpiresAtUtc = utcNow + offerLifetime < lockAt ? utcNow + offerLifetime : lockAt
        };

        transfer.RaiseDomainEvent(new TicketTransferOfferedDomainEvent(transfer.Id));

        return transfer;
    }

    public bool IsOpen(DateTime utcNow) => Status == TicketTransferStatus.Pending && utcNow < ExpiresAtUtc;

    public bool IsAddressedTo(string? verifiedEmail) =>
        verifiedEmail is not null && NormalizeEmail(verifiedEmail) == RecipientEmail;

    /// <summary>The recipient takes the ticket: ownership moves and the code rotates.</summary>
    public Result Accept(Ticket ticket, Customer recipient, Customer holder, DateTime utcNow)
    {
        if (!IsOpen(utcNow))
        {
            return Result.Failure(TicketTransferErrors.NoLongerOpen);
        }

        // The ticket changed hands (or was refunded) since the offer was made.
        if (ticket.Id != TicketId || ticket.CustomerId != FromCustomerId || holder.Id != FromCustomerId)
        {
            return Result.Failure(TicketTransferErrors.NoLongerOpen);
        }

        Result moved = ticket.Transfer(holder, recipient);
        if (moved.IsFailure)
        {
            return moved;
        }

        ToCustomerId = recipient.Id;
        Close(TicketTransferStatus.Accepted, utcNow);

        return Result.Success();
    }

    public Result Decline(DateTime utcNow) => CloseIfOpen(TicketTransferStatus.Declined, utcNow);

    public Result Cancel(DateTime utcNow) => CloseIfOpen(TicketTransferStatus.Canceled, utcNow);

    public void Expire(DateTime utcNow)
    {
        if (Status == TicketTransferStatus.Pending && utcNow >= ExpiresAtUtc)
        {
            Close(TicketTransferStatus.Expired, utcNow);
        }
    }

    private Result CloseIfOpen(TicketTransferStatus status, DateTime utcNow)
    {
        if (!IsOpen(utcNow))
        {
            return Result.Failure(TicketTransferErrors.NoLongerOpen);
        }

        Close(status, utcNow);

        return Result.Success();
    }

    private void Close(TicketTransferStatus status, DateTime utcNow)
    {
        Status = status;
        CompletedAtUtc = utcNow;
        RaiseDomainEvent(new TicketTransferClosedDomainEvent(Id, status));
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}

public sealed class TicketTransferOfferedDomainEvent(Guid transferId) : DomainEvent
{
    public Guid TransferId { get; init; } = transferId;
}

public sealed class TicketTransferClosedDomainEvent(Guid transferId, TicketTransferStatus status) : DomainEvent
{
    public Guid TransferId { get; init; } = transferId;

    public TicketTransferStatus Status { get; init; } = status;
}

public static class TicketTransferErrors
{
    /// <summary>Same answer for unknown, foreign and not-addressed-to-you transfers.</summary>
    public static readonly Error NotFound = Error.NotFound("TicketTransfers.NotFound", "Transfer not found");

    public static readonly Error AlreadyPending = Error.Conflict("TicketTransfers.AlreadyPending", "This ticket already has a transfer waiting to be accepted. Cancel it first.");

    public static readonly Error NoLongerOpen = Error.Conflict("TicketTransfers.NoLongerOpen", "This transfer was already accepted, declined, canceled or has expired");

    public static readonly Error Locked = Error.Problem("TicketTransfers.Locked", "Transfers close shortly before the event starts");

    public static readonly Error InvalidRecipient = Error.Problem("TicketTransfers.InvalidRecipient", "Enter the recipient's email address");

    public static readonly Error CannotTransferToYourself = Error.Problem("TicketTransfers.CannotTransferToYourself", "You already hold this ticket");

    public static readonly Error EmailNotVerified = Error.Problem(
        "TicketTransfers.EmailNotVerified",
        "Verify your email address to send or receive tickets");

    public static readonly Error EventTakenDown = Error.Problem(
        "TicketTransfers.EventTakenDown",
        "Transfers are disabled because this event was removed for policy or legal compliance reasons");

    public static Error MessageTooLong(int max) => Error.Problem("TicketTransfers.MessageTooLong", $"Keep the message under {max} characters");
}

public interface ITicketTransferRepository
{
    Task<TicketTransfer?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TicketTransfer?> GetPendingAsync(Guid ticketId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TicketTransfer>> GetPendingForEventAsync(Guid eventId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TicketTransfer>> GetExpiredPendingAsync(DateTime utcNow, int take, CancellationToken cancellationToken = default);

    void Insert(TicketTransfer transfer);
}
