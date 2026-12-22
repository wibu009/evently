using Evently.Common.Application.EventBus;
using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Organizations.IntegrationEvents.Organizations;

/// <summary>
/// A user gained, changed or lost a role in an organization. Other modules keep a replica of
/// memberships so they can enforce tenant isolation without calling the Organizations module.
/// Consumers must apply it only when <see cref="IntegrationEvent.OccurredOnUtc"/> is newer than
/// what they already hold (messages can arrive out of order).
/// </summary>
public sealed class OrganizationMembershipChangedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid organizationId,
    Guid userId,
    OrganizationRole role,
    bool isMember)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid OrganizationId { get; init; } = organizationId;

    public Guid UserId { get; init; } = userId;

    public OrganizationRole Role { get; init; } = role;

    public bool IsMember { get; init; } = isMember;
}
