using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Organizations.Application.Abstractions.Organizations;

public interface IOrganizationRequest
{
    Guid ActorId { get; }

    OrganizationCapability RequiredCapability { get; }
}

public interface IOrganizationScoped : IOrganizationRequest
{
    Guid OrganizationId { get; }
}

public sealed record OrganizationAccessGrant(Guid OrganizationId, OrganizationRole Role, OrganizationStatus Status);

public interface IOrganizationAccessReader
{
    Task<OrganizationAccessGrant?> ForOrganizationAsync(Guid actorId, Guid organizationId, CancellationToken cancellationToken = default);
}
