namespace Evently.Modules.Ticketing.Domain.Events;

/// <summary>
/// The ticket type's stock row stayed locked by other checkouts longer than allowed.
/// Surfaced to the customer as a retryable conflict, never as a server error.
/// </summary>
public sealed class TicketTypeBusyException : Exception
{
    public TicketTypeBusyException()
    {
    }

    public TicketTypeBusyException(string message)
        : base(message)
    {
    }

    public TicketTypeBusyException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
