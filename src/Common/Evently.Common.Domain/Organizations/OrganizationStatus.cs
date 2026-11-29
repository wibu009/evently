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

/// <summary>
/// What an organization may do before Evently staff verify it (anti-fraud: a fresh account cannot
/// put a stadium on sale). Verified organizations have no such limits.
/// </summary>
public static class UnverifiedOrganizationLimits
{
    /// <summary>Events on sale at the same time.</summary>
    public const int MaxLiveEvents = 3;

    /// <summary>Total tickets across the tiers of one event.</summary>
    public const int MaxCapacityPerEvent = 500;
}
