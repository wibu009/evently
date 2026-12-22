namespace Evently.Modules.Ticketing.Application.Tickets;

/// <summary>Bound from <c>Ticketing:TicketCodes</c>.</summary>
public sealed class TicketCodeOptions
{
    public const int MaxHours = 168;

    /// <summary>
    /// The holder sees the QR code from this long before the start. Earlier it would only help whoever got into the account:
    /// the owner has the time to notice, and the code was never on a screen.
    /// </summary>
    public int ShowHoursBeforeStart { get; init; } = 24;
}
