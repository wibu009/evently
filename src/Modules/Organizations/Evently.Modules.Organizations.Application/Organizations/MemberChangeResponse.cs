namespace Evently.Modules.Organizations.Application.Organizations;

/// <summary>When the change takes effect; null when it already did.</summary>
public sealed record MemberChangeResponse(DateTime? EffectiveAtUtc);
