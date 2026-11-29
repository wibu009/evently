using Evently.Common.Domain;

namespace Evently.Modules.Events.Domain.Organizations;

/// <summary>The seller's legal details or its agreement acceptance changed.</summary>
public sealed class OrganizationSellerChangedDomainEvent(Guid organizationId) : DomainEvent
{
    public Guid OrganizationId { get; init; } = organizationId;
}
