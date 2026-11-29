namespace Evently.Modules.Ticketing.Application.Tickets.Transfers;

/// <summary>Bound from <c>Ticketing:Transfers</c>.</summary>
public sealed class TransferOptions
{
    /// <summary>How long a recipient has to accept.</summary>
    public int OfferLifetimeHours { get; init; } = 48;

    /// <summary>No transfers (offers or acceptances) this close to the event start.</summary>
    public int LockBeforeStartHours { get; init; } = 2;

    /// <summary>Where the links in transfer emails point.</summary>
    public string StorefrontUrl { get; init; } = "http://localhost:5173";

    public int ExpirationIntervalInSeconds { get; init; } = 60;
}
