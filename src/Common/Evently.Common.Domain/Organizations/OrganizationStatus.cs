namespace Evently.Common.Domain.Organizations;

public enum OrganizationStatus
{
    /// <summary>Self-served; may sell, within the unverified limits.</summary>
    Unverified = 0,

    /// <summary>Checked by Evently staff.</summary>
    Verified = 1,

    /// <summary>Blocked by Evently staff: nothing new can be published or sold. Sold tickets stay valid at the door.</summary>
    Suspended = 2
}

/// <summary>How far an unverified organization has grown. Verified organizations have no sales limits.</summary>
public enum SalesLevel
{
    /// <summary>A new organizer: small paid events while Evently gets to know them.</summary>
    Starter = 0,

    /// <summary>Ran at least one paid event to the end: the limits grow on their own.</summary>
    Established = 1,

    /// <summary>Checked by Evently staff: no limits.</summary>
    Verified = 2
}

/// <summary>
/// What an organization may sell before Evently staff verify it (anti-fraud: a fresh account cannot put a stadium
/// on sale and disappear with the money). The risk is money, so the cap is the value of the paid tickets on sale
/// per event; free tickets never count. Limits grow by themselves once an organizer has completed a paid event.
/// </summary>
public static class UnverifiedOrganizationLimits
{
    /// <summary>Events on sale at the same time, for a starter organizer.</summary>
    public const int MaxLiveEvents = 3;

    /// <summary>Events on sale at the same time, once established.</summary>
    public const int EstablishedMaxLiveEvents = 5;

    /// <summary>Completed paid events after which an organizer is established.</summary>
    public const int CompletedPaidEventsToEstablish = 1;

    /// <summary>How much more an established organizer may put on sale per event than a starter.</summary>
    public const int EstablishedValueMultiplier = 5;

    public static SalesLevel LevelOf(OrganizationStatus status, int completedPaidEvents)
    {
        if (status == OrganizationStatus.Verified)
        {
            return SalesLevel.Verified;
        }

        return completedPaidEvents >= CompletedPaidEventsToEstablish ? SalesLevel.Established : SalesLevel.Starter;
    }

    public static int MaxLiveEventsFor(SalesLevel level) =>
        level == SalesLevel.Established ? EstablishedMaxLiveEvents : MaxLiveEvents;

    /// <summary>
    /// Face value of paid tickets one event may put on sale, in major units of <paramref name="currency"/>.
    /// Roughly USD 2,000 for a starter; currencies not listed use the USD figure.
    /// </summary>
    public static decimal MaxPaidValuePerEvent(SalesLevel level, string currency)
    {
        decimal starter = (currency ?? string.Empty).Trim().ToUpperInvariant() switch
        {
            "VND" => 50_000_000m,
            "JPY" => 300_000m,
            "KRW" => 2_500_000m,
            "IDR" => 30_000_000m,
            "THB" => 70_000m,
            "PHP" => 100_000m,
            "INR" => 150_000m,
            "MYR" => 9_000m,
            "HKD" => 16_000m,
            "SEK" => 20_000m,
            "NOK" => 20_000m,
            "DKK" => 14_000m,
            "CAD" => 2_800m,
            "AUD" => 3_000m,
            "NZD" => 3_300m,
            "SGD" => 2_600m,
            _ => 2_000m
        };

        return level == SalesLevel.Established ? starter * EstablishedValueMultiplier : starter;
    }
}
