using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Events.Infrastructure.Events;

internal sealed class EventRevisionRepository(EventsDbContext context) : IEventRevisionRepository
{
    public async Task<int> GetNextRevisionNumberAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        int? max = await context.EventRevisions
            .Where(r => r.EventId == eventId)
            .Select(r => (int?)r.RevisionNumber)
            .MaxAsync(cancellationToken);

        return (max ?? 0) + 1;
    }

    public void Insert(EventRevision revision) => context.EventRevisions.Add(revision);

    public void InsertAttestation(EventPublishAttestation attestation) => context.EventPublishAttestations.Add(attestation);
}
