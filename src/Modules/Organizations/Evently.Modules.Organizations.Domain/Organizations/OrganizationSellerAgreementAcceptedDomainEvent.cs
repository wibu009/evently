using Evently.Common.Domain;

namespace Evently.Modules.Organizations.Domain.Organizations;

public sealed class OrganizationSellerAgreementAcceptedDomainEvent(Guid acceptanceId, Guid organizationId) : DomainEvent
{
    public Guid AcceptanceId { get; init; } = acceptanceId;

    public Guid OrganizationId { get; init; } = organizationId;
}
