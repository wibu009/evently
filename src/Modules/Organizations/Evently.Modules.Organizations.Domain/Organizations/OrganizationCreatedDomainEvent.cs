using Evently.Common.Domain;

namespace Evently.Modules.Organizations.Domain.Organizations;

public sealed class OrganizationCreatedDomainEvent(Guid organizationId) : DomainEvent
{
    public Guid OrganizationId { get; init; } = organizationId;
}
