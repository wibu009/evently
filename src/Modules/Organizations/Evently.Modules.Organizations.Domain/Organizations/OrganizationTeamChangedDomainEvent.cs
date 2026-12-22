using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Organizations.Domain.Organizations;

public enum TeamChange
{
    Invited = 0,
    RoleChanged = 1,
    Removed = 2,
    OwnerExitScheduled = 3,
    OwnerExitCancelled = 4
}

/// <summary>Something changed in who may act for the organization. The owners get an email about it.</summary>
public sealed class OrganizationTeamChangedDomainEvent(
    Guid organizationId,
    TeamChange change,
    string email,
    OrganizationRole? role,
    Guid changedBy,
    DateTime? effectiveAtUtc) : DomainEvent
{
    public Guid OrganizationId { get; init; } = organizationId;

    public TeamChange Change { get; init; } = change;

    public string Email { get; init; } = email;

    /// <summary>The role after the change; null when the person leaves.</summary>
    public OrganizationRole? Role { get; init; } = role;

    public Guid ChangedBy { get; init; } = changedBy;

    public DateTime? EffectiveAtUtc { get; init; } = effectiveAtUtc;
}
