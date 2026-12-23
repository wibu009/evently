namespace Evently.Common.Domain.Refunds;

/// <summary>
/// What a buyer may expect when they change their mind, ordered from the strictest to the most generous. It never limits
/// what the organizer may give back, and it does not apply when the organizer cancels or moves the event.
/// </summary>
public enum RefundPolicy
{
    /// <summary>No refunds for a change of mind.</summary>
    None = 0,

    /// <summary>The buyer asks and the organizer decides.</summary>
    OnRequest = 1,

    /// <summary>Automatic until 30 days before the event starts, on request afterwards.</summary>
    ThirtyDays = 2,

    /// <summary>Automatic until 7 days before the event starts, on request afterwards.</summary>
    SevenDays = 3,

    /// <summary>Automatic until 1 day before the event starts, on request afterwards.</summary>
    OneDay = 4
}

public static class RefundPolicies
{
    /// <summary>The policy of a new event until its organizer picks another one.</summary>
    public const RefundPolicy Default = RefundPolicy.SevenDays;

    /// <summary>Until when a buyer gets their money back without anybody's approval; null when the policy never allows that.</summary>
    public static DateTime? AutomaticUntilUtc(this RefundPolicy policy, DateTime startsAtUtc) => policy switch
    {
        RefundPolicy.ThirtyDays => startsAtUtc.AddDays(-30),
        RefundPolicy.SevenDays => startsAtUtc.AddDays(-7),
        RefundPolicy.OneDay => startsAtUtc.AddDays(-1),
        _ => null
    };

    public static bool IsAtLeastAsGenerousAs(this RefundPolicy policy, RefundPolicy other) => policy >= other;
}
