using Evently.Common.Domain;

namespace Evently.Modules.Events.Domain.Organizations;

public sealed class OrganizationCreatedDomainEvent(Guid organizationId) : DomainEvent
{
    public Guid OrganizationId { get; init; } = organizationId;
}
