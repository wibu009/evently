using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Payments.Domain.Organizations;

/// <summary>
/// Read-only replica of an organization membership owned by the Organizations module.
/// </summary>
public sealed class OrganizationMembership
{
    public Guid OrganizationId { get; private set; }

    public Guid UserId { get; private set; }

    public OrganizationRole Role { get; private set; }

    public bool IsMember { get; private set; }

    public DateTime ChangedAtUtc { get; private set; }
}
