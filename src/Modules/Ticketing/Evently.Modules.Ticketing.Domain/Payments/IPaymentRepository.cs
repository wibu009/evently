using Evently.Modules.Ticketing.Domain.Events;

namespace Evently.Modules.Ticketing.Domain.Payments;

public interface IPaymentRepository
{
    Task<Payment?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    /// <summary>The payment with this gateway id on the given connection (null = the platform gateway).</summary>
    Task<Payment?> GetByTransactionReferenceAsync(string transactionReference, Guid? paymentConnectionId, CancellationToken cancellationToken = default);
    Task<Payment?> GetForOrderAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Payment>> GetForEventAsync(Event @event, CancellationToken cancellationToken = default);
    void Insert(Payment payment);
}
