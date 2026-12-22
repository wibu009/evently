using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Payments.Infrastructure.Payments;

internal sealed class PaymentConnectionRepository(PaymentsDbContext context) : IPaymentConnectionRepository
{
    public Task<PaymentConnection?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.PaymentConnections.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PaymentConnection>> GetByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default) =>
        await context.PaymentConnections
            .Where(c => c.OrganizationId == organizationId)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<PaymentConnection?> GetActiveForOrganizationAsync(
        Guid organizationId,
        string currency,
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        List<PaymentConnection> active = await context.PaymentConnections
            .Where(c => c.OrganizationId == organizationId && c.Status == PaymentConnectionStatus.Active && c.ActiveFromUtc <= utcNow)
            .OrderByDescending(c => c.ActiveFromUtc)
            .ToListAsync(cancellationToken);

        return active.FirstOrDefault(c => c.SupportsCurrency(currency));
    }

    public Task<bool> HasPublishedFutureEventsAsync(Guid organizationId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        context.Events.AnyAsync(
            e => e.OrganizationId == organizationId && !e.Canceled && !e.TakenDown && e.StartAtUtc > utcNow,
            cancellationToken);

    public Task<bool> HasReceivedPaymentsAsync(Guid organizationId, CancellationToken cancellationToken = default) =>
        context.Payments.AnyAsync(p => p.OrganizationId == organizationId && p.PaidAtUtc != null && p.Amount > 0, cancellationToken);

    public Task<PaymentConnection?> GetByExternalAccountAsync(string externalAccountId, CancellationToken cancellationToken = default) =>
        context.PaymentConnections
            .Where(c => c.ExternalAccountId == externalAccountId && c.Status != PaymentConnectionStatus.Disabled)
            .OrderByDescending(c => c.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public void Insert(PaymentConnection connection) => context.PaymentConnections.Add(connection);
}
