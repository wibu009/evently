using Evently.Common.Domain;

namespace Evently.Modules.Organizations.Domain.Organizations;

public sealed class OrganizationBillingEmailChangedDomainEvent(Guid organizationId, string previousEmail, string newEmail) : DomainEvent
{
    public Guid OrganizationId { get; init; } = organizationId;

    public string PreviousEmail { get; init; } = previousEmail;

    public string NewEmail { get; init; } = newEmail;
}
