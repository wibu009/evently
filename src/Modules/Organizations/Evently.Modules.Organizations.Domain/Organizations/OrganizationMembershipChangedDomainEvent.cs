using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Organizations.Domain.Organizations;

/// <summary>A user gained, changed or lost a role in an organization (replicated to other modules).</summary>
public sealed class OrganizationMembershipChangedDomainEvent(Guid organizationId, Guid userId, OrganizationRole role, bool isMember) : DomainEvent
{
    public Guid OrganizationId { get; init; } = organizationId;

    public Guid UserId { get; init; } = userId;

    public OrganizationRole Role { get; init; } = role;

    public bool IsMember { get; init; } = isMember;
}
