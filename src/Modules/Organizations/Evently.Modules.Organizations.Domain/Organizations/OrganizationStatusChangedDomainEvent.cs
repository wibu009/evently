using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Organizations.Domain.Organizations;

public sealed class OrganizationStatusChangedDomainEvent(Guid organizationId, OrganizationStatus status) : DomainEvent
{
    public Guid OrganizationId { get; init; } = organizationId;

    public OrganizationStatus Status { get; init; } = status;
}
