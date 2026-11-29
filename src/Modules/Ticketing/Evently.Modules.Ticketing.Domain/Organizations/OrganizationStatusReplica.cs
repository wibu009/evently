using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Ticketing.Domain.Organizations;

/// <summary>Replica of an organization's status (Events module). Absent row = never suspended.</summary>
public sealed class OrganizationStatusReplica
{
    // Materialized by EF Core only; rows are written by the status store.
    public Guid OrganizationId { get; private set; }

    public OrganizationStatus Status { get; private set; }

    public DateTime ChangedAtUtc { get; private set; }
}
