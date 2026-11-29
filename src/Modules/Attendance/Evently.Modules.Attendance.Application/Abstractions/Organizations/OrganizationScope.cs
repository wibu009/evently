using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Attendance.Application.Abstractions.Organizations;

/// <summary>An organizer-side request: the actor must hold <see cref="RequiredCapability"/> in the organization owning the event.</summary>
public interface IEventScoped
{
    Guid ActorId { get; }

    Guid EventId { get; }

    OrganizationCapability RequiredCapability { get; }
}

public interface IOrganizationAccessReader
{
    Task<OrganizationRole?> ForEventAsync(Guid actorId, Guid eventId, CancellationToken cancellationToken);
}

/// <summary>Applies membership changes published by the Events module (idempotent, ignores stale messages).</summary>
public interface IOrganizationMembershipStore
{
    Task ApplyAsync(
        Guid organizationId,
        Guid userId,
        OrganizationRole role,
        bool isMember,
        DateTime changedAtUtc,
        CancellationToken cancellationToken);
}
