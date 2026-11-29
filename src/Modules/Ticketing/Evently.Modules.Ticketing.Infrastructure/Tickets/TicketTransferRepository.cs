using Evently.Modules.Ticketing.Domain.Tickets;
using Evently.Modules.Ticketing.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Ticketing.Infrastructure.Tickets;

internal sealed class TicketTransferRepository(TicketingDbContext context) : ITicketTransferRepository
{
    public Task<TicketTransfer?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.TicketTransfers.SingleOrDefaultAsync(t => t.Id == id, cancellationToken);

    public Task<TicketTransfer?> GetPendingAsync(Guid ticketId, CancellationToken cancellationToken = default) =>
        context.TicketTransfers.SingleOrDefaultAsync(t => t.TicketId == ticketId && t.Status == TicketTransferStatus.Pending, cancellationToken);

    public async Task<IReadOnlyList<TicketTransfer>> GetPendingForEventAsync(Guid eventId, CancellationToken cancellationToken = default) =>
        await context.TicketTransfers
            .Where(t => t.EventId == eventId && t.Status == TicketTransferStatus.Pending)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TicketTransfer>> GetExpiredPendingAsync(DateTime utcNow, int take, CancellationToken cancellationToken = default) =>
        await context.TicketTransfers
            .Where(t => t.Status == TicketTransferStatus.Pending && t.ExpiresAtUtc <= utcNow)
            .OrderBy(t => t.ExpiresAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);

    public void Insert(TicketTransfer transfer) => context.TicketTransfers.Add(transfer);
}
