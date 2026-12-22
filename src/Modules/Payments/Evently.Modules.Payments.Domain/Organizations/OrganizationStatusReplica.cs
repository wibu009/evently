using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Payments.Domain.Organizations;

public sealed class OrganizationStatusReplica
{
    public Guid OrganizationId { get; private set; }

    public OrganizationStatus Status { get; private set; }

    public DateTime ChangedAtUtc { get; private set; }
}
