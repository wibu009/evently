using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Tickets;
using Evently.Modules.Ticketing.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Evently.Modules.Ticketing.Infrastructure.Orders;

internal sealed class OrderRepository(TicketingDbContext context) : IOrderRepository
{
    public async Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Orders
            .Include(o => o.OrderItems)
            .SingleOrDefaultAsync(o => o.Id == id, cancellationToken);
    }

    public async Task<Order?> GetWithLockAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // NO KEY: rows that merely refer to the order (a payment, a ticket) can still be written meanwhile.
        await context.Database.ExecuteSqlAsync($"SELECT id FROM ticketing.orders WHERE id = {id} FOR NO KEY UPDATE", cancellationToken);

        // What this scope read before it held the lock may be out of date by now, and EF would hand it out again.
        var known = context.ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Unchanged && BelongsTo(e.Entity, id))
            .ToList();
        foreach (EntityEntry entry in known)
        {
            await entry.ReloadAsync(cancellationToken);
        }

        return await GetAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> GetPaidForEventAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        return await (
            from order in context.Orders
            join item in context.OrderItems on order.Id equals item.OrderId
            join ticketType in context.TicketTypes on item.TicketTypeId equals ticketType.Id
            where ticketType.EventId == eventId && order.Status == OrderStatus.Paid
            select order)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> GetPendingForEventAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        return await (
            from order in context.Orders
            join item in context.OrderItems on order.Id equals item.OrderId
            join ticketType in context.TicketTypes on item.TicketTypeId equals ticketType.Id
            where ticketType.EventId == eventId && order.Status == OrderStatus.Pending
            select order)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public void Insert(Order order)
    {
        context.Orders.Add(order);
    }

    private bool BelongsTo(object entity, Guid orderId) => entity switch
    {
        Order order => order.Id == orderId,
        Ticket ticket => ticket.OrderId == orderId,
        OrderRefund refund => refund.OrderId == orderId,
        OrderRefundTicket returned => context.OrderRefunds.Local.Any(r => r.Id == returned.RefundId && r.OrderId == orderId),
        _ => false
    };
}
