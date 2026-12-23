using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Payments.Infrastructure.Payments;

internal sealed class PaymentRefundRepository(PaymentsDbContext context) : IPaymentRefundRepository
{
    public Task<PaymentRefund?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.PaymentRefunds.SingleOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PaymentRefund>> GetForPaymentAsync(Guid paymentId, CancellationToken cancellationToken = default) =>
        await context.PaymentRefunds.Where(r => r.PaymentId == paymentId).OrderBy(r => r.CreatedAtUtc).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PaymentRefund>> GetDueAsync(DateTime utcNow, int take, CancellationToken cancellationToken = default) =>
        await context.PaymentRefunds
            .Where(r => r.NextActionAtUtc != null && r.NextActionAtUtc <= utcNow)
            .OrderBy(r => r.NextActionAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);

    public void Insert(PaymentRefund refund) => context.PaymentRefunds.Add(refund);
}
