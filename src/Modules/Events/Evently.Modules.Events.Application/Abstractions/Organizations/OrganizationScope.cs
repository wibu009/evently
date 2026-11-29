using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Abstractions.Organizations;

/// <summary>
/// A request made on behalf of an organization. <see cref="OrganizationAccessBehavior{TRequest,TResponse}"/>
/// checks, before the handler runs, that <see cref="ActorId"/> holds a role in the organization that owns the
/// target and that the role grants <see cref="RequiredCapability"/>. Anything else answers "not found".
/// Implement exactly one of the scoped interfaces below.
/// </summary>
public interface IOrganizationRequest
{
    Guid ActorId { get; }

    OrganizationCapability RequiredCapability { get; }
}

public interface IOrganizationScoped : IOrganizationRequest
{
    Guid OrganizationId { get; }
}

public interface IEventScoped : IOrganizationRequest
{
    Guid EventId { get; }
}

public interface ITicketTypeScoped : IOrganizationRequest
{
    Guid TicketTypeId { get; }
}

/// <summary>The caller's standing in the organization that owns a resource.</summary>
public sealed record OrganizationAccessGrant(Guid OrganizationId, OrganizationRole Role, OrganizationStatus Status);

public interface IOrganizationAccessReader
{
    Task<OrganizationAccessGrant?> ForOrganizationAsync(Guid actorId, Guid organizationId, CancellationToken cancellationToken = default);

    Task<OrganizationAccessGrant?> ForEventAsync(Guid actorId, Guid eventId, CancellationToken cancellationToken = default);

    Task<OrganizationAccessGrant?> ForTicketTypeAsync(Guid actorId, Guid ticketTypeId, CancellationToken cancellationToken = default);

    /// <summary>Owner of an event or tier regardless of the caller — used to file denied attempts under the right organization.</summary>
    Task<Guid?> OwnerOfEventAsync(Guid eventId, CancellationToken cancellationToken = default);

    Task<Guid?> OwnerOfTicketTypeAsync(Guid ticketTypeId, CancellationToken cancellationToken = default);
}
