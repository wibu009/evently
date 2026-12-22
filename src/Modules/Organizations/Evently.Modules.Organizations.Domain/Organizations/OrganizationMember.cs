using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Organizations.Domain.Organizations;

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

    public string Email { get; private set; } = string.Empty;

    public OrganizationRole Role { get; private set; }

    public DateTime InvitedAtUtc { get; private init; }

    public DateTime? JoinedAtUtc { get; private set; }

    /// <summary>When this person became an owner. Null for owners from before it was recorded: they count as the most senior.</summary>
    public DateTime? OwnerSinceUtc { get; private set; }

    /// <summary>When this owner is removed, or loses the role, unless an owner cancels it first.</summary>
    public DateTime? OwnerExitAtUtc { get; private set; }

    /// <summary>The role the owner gets at <see cref="OwnerExitAtUtc"/>; null when they are removed.</summary>
    public OrganizationRole? OwnerExitRole { get; private set; }

    public Guid? OwnerExitRequestedBy { get; private set; }

    public bool IsActive => UserId is not null;

    internal bool IsActiveOwner => Role == OrganizationRole.Owner && UserId is not null;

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
            JoinedAtUtc = utcNow,
            OwnerSinceUtc = utcNow
        };

    internal void Accept(Guid userId, DateTime utcNow)
    {
        UserId = userId;
        JoinedAtUtc = utcNow;
        OwnerSinceUtc = Role == OrganizationRole.Owner ? utcNow : null;
    }

    internal void ChangeRole(OrganizationRole role, DateTime utcNow)
    {
        if (role != Role)
        {
            OwnerSinceUtc = role == OrganizationRole.Owner && UserId is not null ? utcNow : null;
        }

        Role = role;
        CancelOwnerExit();
    }

    internal void ScheduleOwnerExit(OrganizationRole? role, Guid requestedBy, DateTime atUtc)
    {
        OwnerExitAtUtc = atUtc;
        OwnerExitRole = role;
        OwnerExitRequestedBy = requestedBy;
    }

    internal void CancelOwnerExit()
    {
        OwnerExitAtUtc = null;
        OwnerExitRole = null;
        OwnerExitRequestedBy = null;
    }
}
