using Evently.Common.Domain;

namespace Evently.Modules.Events.Domain.Events;

/// <summary>
/// Immutable append-only snapshot of an event captured whenever a public event is published,
/// edited, or taken down so evidence cannot be erased after a complaint.
/// </summary>
public sealed class EventRevision : Entity
{
    private EventRevision()
    {
    }

    public Guid Id { get; private init; }

    public Guid EventId { get; private init; }

    public Guid OrganizationId { get; private init; }

    public int RevisionNumber { get; private init; }

    public string Action { get; private init; } = string.Empty;

    public Guid ActorId { get; private init; }

    public string? ClientIp { get; private init; }

    public DateTime OccurredAtUtc { get; private init; }

    public string SnapshotJson { get; private init; } = string.Empty;

    public static EventRevision Capture(
        Guid eventId,
        Guid organizationId,
        int revisionNumber,
        string action,
        Guid actorId,
        string? clientIp,
        DateTime utcNow,
        string snapshotJson) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            EventId = eventId,
            OrganizationId = organizationId,
            RevisionNumber = revisionNumber,
            Action = action.Length > 40 ? action[..40] : action,
            ActorId = actorId,
            ClientIp = clientIp is { Length: > 64 } ? clientIp[..64] : clientIp,
            OccurredAtUtc = utcNow,
            SnapshotJson = snapshotJson
        };
}

public interface IEventRevisionRepository
{
    Task<int> GetNextRevisionNumberAsync(Guid eventId, CancellationToken cancellationToken = default);

    void Insert(EventRevision revision);

    void InsertAttestation(EventPublishAttestation attestation);
}
