using Evently.Modules.Ticketing.Domain.Revenue;
using Evently.Modules.Ticketing.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Ticketing.Infrastructure.Revenue;

internal sealed class RevenueLedgerRepository(TicketingDbContext context) : IRevenueLedgerRepository
{
    public async Task LockOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default) =>
        // Transaction-scoped advisory lock keyed by the organization: released on commit/rollback.
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({organizationId.ToString()}, 0))",
            cancellationToken);

    public Task<bool> HasSourceAsync(Guid sourceId, CancellationToken cancellationToken = default) =>
        context.RevenueLedger.AnyAsync(e => e.SourceId == sourceId, cancellationToken);

    public async Task<decimal> GetYearGrossAsync(Guid organizationId, string currency, int year, CancellationToken cancellationToken = default)
    {
        var from = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        DateTime to = from.AddYears(1);

        return await context.RevenueLedger
            .Where(e => e.OrganizationId == organizationId && e.Currency == currency && e.OccurredAtUtc >= from && e.OccurredAtUtc < to)
            .SumAsync(e => e.Gross, cancellationToken);
    }

    public async Task<IReadOnlyList<RevenueEntry>> GetSaleEntriesAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        await context.RevenueLedger
            .Where(e => e.OrderId == orderId && e.Kind == RevenueEntryKind.Sale)
            .OrderBy(e => e.OrderItemId)
            .ToListAsync(cancellationToken);

    public void InsertRange(IEnumerable<RevenueEntry> entries) => context.RevenueLedger.AddRange(entries);
}
