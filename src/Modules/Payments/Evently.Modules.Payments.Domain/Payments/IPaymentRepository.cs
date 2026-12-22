namespace Evently.Modules.Payments.Domain.Payments;

public interface IPaymentRepository
{
    Task<Payment?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Payment?> GetByTransactionReferenceAsync(string transactionReference, Guid? paymentConnectionId, CancellationToken cancellationToken = default);

    Task<Payment?> GetForOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    void Insert(Payment payment);
}
