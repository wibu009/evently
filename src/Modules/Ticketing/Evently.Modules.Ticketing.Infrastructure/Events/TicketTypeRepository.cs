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
            return await context
                .TicketTypes
                .FromSql(
                    $"""
                     SELECT id, event_id, name, price, currency, quantity, available_quantity, max_per_order
                     FROM ticketing.ticket_types
                     WHERE id = {id}
                     FOR UPDATE
                     """)
                .SingleOrDefaultAsync(cancellationToken);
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