using Evently.Modules.Events.Domain.Moderation;
using Evently.Modules.Events.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Events.Infrastructure.Moderation;

internal sealed class ModerationReportRepository(EventsDbContext context) : IModerationReportRepository
{
    public Task<ModerationReport?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.ModerationReports.SingleOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ModerationReport>> GetOpenForEventAsync(Guid eventId, CancellationToken cancellationToken = default) =>
        await context.ModerationReports
            .Where(r => r.EventId == eventId && (r.Status == ModerationReportStatus.Open || r.Status == ModerationReportStatus.Reviewing))
            .ToListAsync(cancellationToken);

    public void Insert(ModerationReport report) => context.ModerationReports.Add(report);
}
