namespace Evently.Modules.Organizations.Domain.Events;

/// <summary>
/// Consumer-owned replica of an event's lifecycle inside <c>organizations.organization_events</c> so Console
/// platform organization summaries compute event counts without querying the <c>events</c> schema.
/// </summary>
public sealed class OrganizationEventReplica
{
    private OrganizationEventReplica()
    {
    }

    public Guid EventId { get; private init; }

    public Guid OrganizationId { get; private set; }

    /// <summary>0 = Draft, 1 = Published, 2 = Completed, 3 = Canceled, 4 = TakenDown.</summary>
    public int Status { get; private set; }

    public DateTime StartAtUtc { get; private set; }

    public DateTime? EndAtUtc { get; private set; }

    public DateTime ChangedAtUtc { get; private set; }

    public static OrganizationEventReplica Create(
        Guid eventId,
        Guid organizationId,
        int status,
        DateTime startAtUtc,
        DateTime? endAtUtc,
        DateTime changedAtUtc) =>
        new()
        {
            EventId = eventId,
            OrganizationId = organizationId,
            Status = status,
            StartAtUtc = startAtUtc,
            EndAtUtc = endAtUtc,
            ChangedAtUtc = changedAtUtc
        };
}

public interface IOrganizationEventReplicaStore
{
    Task<Guid?> UpsertAsync(
        Guid eventId,
        Guid? organizationId,
        int status,
        DateTime? startAtUtc,
        DateTime? endAtUtc,
        DateTime changedAtUtc,
        CancellationToken cancellationToken = default);
}
