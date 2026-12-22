using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Organizations.Domain.Organizations;

public sealed class OrganizationMemberInvitedDomainEvent(Guid organizationId, Guid memberId, string email, OrganizationRole role) : DomainEvent
{
    public Guid OrganizationId { get; init; } = organizationId;

    public Guid MemberId { get; init; } = memberId;

    public string Email { get; init; } = email;

    public OrganizationRole Role { get; init; } = role;
}
