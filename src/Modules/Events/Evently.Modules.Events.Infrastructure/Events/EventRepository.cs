using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Events.Infrastructure.Events;

internal sealed class EventRepository(EventsDbContext context) : IEventRepository
{
    public async Task<Event?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        return await context.Events.SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<Event?> GetWithImagesAsync(Guid id, CancellationToken cancellationToken)
    {
        return await context.Events
            .Include(e => e.Images)
            .SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<bool> TrySaveDraftCurrencyAsync(Event @event, CancellationToken cancellationToken)
    {
        int updated = await context.Events
            .Where(e => e.Id == @event.Id && e.Status == EventStatus.Draft)
            .ExecuteUpdateAsync(set => set.SetProperty(e => e.Currency, @event.Currency), cancellationToken);

        return updated == 1;
    }

    public void Insert(Event @event)
    {
        context.Events.Add(@event);
    }
}
