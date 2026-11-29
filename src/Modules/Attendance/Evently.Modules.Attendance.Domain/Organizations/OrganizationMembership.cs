using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Attendance.Domain.Organizations;

/// <summary>
/// Read-only replica of an organization membership owned by the Events module. Written only by
/// <c>OrganizationMembershipChangedIntegrationEvent</c>; removed members stay as tombstones
/// (<see cref="IsMember"/> = false) so out-of-order messages cannot resurrect them.
/// </summary>
public sealed class OrganizationMembership
{
    // Materialized by EF Core only; rows are written by the membership store.

    public Guid OrganizationId { get; private set; }

    public Guid UserId { get; private set; }

    public OrganizationRole Role { get; private set; }

    public bool IsMember { get; private set; }

    public DateTime ChangedAtUtc { get; private set; }
}
