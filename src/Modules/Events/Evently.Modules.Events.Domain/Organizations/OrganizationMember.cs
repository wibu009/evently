using Evently.Common.Domain.Organizations;
using Evently.Common.Domain;

namespace Evently.Modules.Events.Domain.Organizations;

/// <summary>
/// A seat in an organization. Invitations are addressed to an email; the seat is bound to a user
/// when that person signs in to Studio with a verified matching email.
/// </summary>
public sealed class OrganizationMember : Entity
{
    private OrganizationMember()
    {
    }

    public Guid Id { get; private init; }

    public Guid OrganizationId { get; private init; }

    /// <summary>Null while the invitation has not been accepted.</summary>
    public Guid? UserId { get; private set; }

    public string Email { get; private set; }

    public OrganizationRole Role { get; private set; }

    public DateTime InvitedAtUtc { get; private init; }

    public DateTime? JoinedAtUtc { get; private set; }

    public bool IsActive => UserId is not null;

    internal static OrganizationMember Invite(Guid organizationId, string email, OrganizationRole role, DateTime utcNow) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            OrganizationId = organizationId,
            Email = email,
            Role = role,
            InvitedAtUtc = utcNow
        };

    internal static OrganizationMember Founder(Guid organizationId, Guid userId, string email, DateTime utcNow) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            OrganizationId = organizationId,
            UserId = userId,
            Email = email,
            Role = OrganizationRole.Owner,
            InvitedAtUtc = utcNow,
            JoinedAtUtc = utcNow
        };

    internal void Accept(Guid userId, DateTime utcNow)
    {
        UserId = userId;
        JoinedAtUtc = utcNow;
    }

    internal void ChangeRole(OrganizationRole role) => Role = role;
}
