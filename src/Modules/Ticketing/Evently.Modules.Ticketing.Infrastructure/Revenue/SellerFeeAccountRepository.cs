using Evently.Modules.Ticketing.Domain.Revenue;
using Evently.Modules.Ticketing.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Ticketing.Infrastructure.Revenue;

internal sealed class SellerFeeAccountRepository(TicketingDbContext context) : ISellerFeeAccountRepository
{
    public Task<SellerFeeAccount?> GetAsync(Guid organizationId, string currency, CancellationToken cancellationToken = default)
    {
        string normalized = currency.Trim().ToUpperInvariant();
        return context.SellerFeeAccounts.SingleOrDefaultAsync(
            a => a.OrganizationId == organizationId && a.Currency == normalized,
            cancellationToken);
    }

    public async Task<IReadOnlyList<SellerFeeAccount>> GetByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default) =>
        await context.SellerFeeAccounts
            .Where(a => a.OrganizationId == organizationId)
            .OrderBy(a => a.Currency)
            .ToListAsync(cancellationToken);

    public Task<bool> IsOrganizationBlockedAsync(Guid organizationId, CancellationToken cancellationToken = default) =>
        context.SellerFeeAccounts.AnyAsync(a => a.OrganizationId == organizationId && a.BillingBlocked, cancellationToken);

    public void Insert(SellerFeeAccount account) => context.SellerFeeAccounts.Add(account);

    public void InsertSettlement(FeeSettlement settlement) => context.FeeSettlements.Add(settlement);
}
