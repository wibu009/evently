using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Payments.Infrastructure.Payments;

internal sealed class PaymentRepository(PaymentsDbContext context) : IPaymentRepository
{
    public Task<Payment?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Payments.SingleOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<Payment?> GetWithLockAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await context.Database.ExecuteSqlAsync($"SELECT 1 FROM payments.payments WHERE id = {id} FOR UPDATE", cancellationToken);

        Payment? payment = await GetAsync(id, cancellationToken);
        if (payment is not null)
        {
            // It may have been read before the lock was granted.
            await context.Entry(payment).ReloadAsync(cancellationToken);
        }

        return payment;
    }

    public Task<Payment?> GetByTransactionReferenceAsync(string transactionReference, Guid? paymentConnectionId, CancellationToken cancellationToken = default) =>
        context.Payments.SingleOrDefaultAsync(
            p => p.TransactionReference == transactionReference && p.PaymentConnectionId == paymentConnectionId,
            cancellationToken);

    public Task<Payment?> GetForOrderAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        context.Payments
            .Where(p => p.OrderId == orderId)
            .OrderBy(p => p.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public void Insert(Payment payment) => context.Payments.Add(payment);
}
