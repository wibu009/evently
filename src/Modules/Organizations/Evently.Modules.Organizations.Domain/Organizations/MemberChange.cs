namespace Evently.Modules.Organizations.Domain.Organizations;

/// <summary>When a change to the team takes effect: null means it already did.</summary>
public sealed record MemberChange(DateTime? EffectiveAtUtc)
{
    public static readonly MemberChange Now = new((DateTime?)null);
}
