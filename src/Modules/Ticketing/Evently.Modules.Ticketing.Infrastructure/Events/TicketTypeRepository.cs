using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Evently.Modules.Ticketing.Infrastructure.Events;

internal sealed class TicketTypeRepository(TicketingDbContext context) : ITicketTypeRepository
{
    public async Task<TicketType?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.TicketTypes.SingleOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<TicketType?> GetWithLockAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // Checkout transactions hold this row for milliseconds. Waiting briefly (instead of
        // NOWAIT) lets a crowd of buyers queue up fairly; only a genuinely stuck lock fails.
        // SET LOCAL is scoped to the surrounding checkout transaction.
        await context.Database.ExecuteSqlRawAsync("SET LOCAL lock_timeout = '3s'", cancellationToken);

        try
        {
            bool known = context.TicketTypes.Local.Any(t => t.Id == id);
            TicketType? ticketType = await context
                .TicketTypes
                .FromSql(
                    $"""
                     SELECT id, event_id, name, price, currency, quantity, available_quantity, max_per_order
                     FROM ticketing.ticket_types
                     WHERE id = {id}
                     FOR UPDATE
                     """)
                .SingleOrDefaultAsync(cancellationToken);

            // Read earlier in this scope, so EF kept the old numbers: other buyers may have changed the stock since.
            if (ticketType is not null && known && context.Entry(ticketType).State == EntityState.Unchanged)
            {
                await context.Entry(ticketType).ReloadAsync(cancellationToken);
            }

            return ticketType;
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.LockNotAvailable)
        {
            throw new TicketTypeBusyException($"Ticket type {id} is locked by concurrent checkouts.", exception);
        }
    }
    public void Insert(TicketType ticketType)
    {
        context.TicketTypes.Add(ticketType);
    }

    public void InsertRange(IEnumerable<TicketType> ticketTypes)
    {
        context.TicketTypes.AddRange(ticketTypes);
    }
}