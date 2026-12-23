using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Ticketing.Infrastructure.Refunds;

internal sealed class OrderRefundRepository(TicketingDbContext context) : IOrderRefundRepository
{
    public Task<OrderRefund?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.OrderRefunds.Include(r => r.Tickets).SingleOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<OrderRefund>> GetForOrderAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        await context.OrderRefunds
            .Include(r => r.Tickets)
            .Where(r => r.OrderId == orderId)
            .OrderBy(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public void Insert(OrderRefund refund) => context.OrderRefunds.Add(refund);
}
