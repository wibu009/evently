namespace Evently.Modules.Ticketing.Domain.Orders;

public interface IOrderRepository
{
    Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// The current order, locked until the surrounding transaction ends: refunds, ticket issuance and their answers about
    /// one order take turns.
    /// </summary>
    Task<Order?> GetWithLockAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Order>> GetPaidForEventAsync(Guid eventId, CancellationToken cancellationToken = default);

    /// <summary>Unpaid orders still in checkout for the event.</summary>
    Task<IReadOnlyList<Order>> GetPendingForEventAsync(Guid eventId, CancellationToken cancellationToken = default);

    void Insert(Order order);
}
