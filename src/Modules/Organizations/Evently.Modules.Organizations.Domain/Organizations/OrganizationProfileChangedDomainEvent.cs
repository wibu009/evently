using Evently.Common.Domain;

namespace Evently.Modules.Organizations.Domain.Organizations;

/// <summary>An organization's public profile, appearance, or verification request changed.</summary>
public sealed class OrganizationProfileChangedDomainEvent(Guid organizationId) : DomainEvent
{
    public Guid OrganizationId { get; init; } = organizationId;
}
