namespace Evently.Modules.Payments.Domain.Payments;

public interface IPaymentConnectionRepository
{
    Task<PaymentConnection?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PaymentConnection>> GetByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);

    Task<PaymentConnection?> GetActiveForOrganizationAsync(Guid organizationId, string currency, DateTime utcNow, CancellationToken cancellationToken = default);

    Task<bool> HasPublishedFutureEventsAsync(Guid organizationId, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Fans have already paid this organization through Evently, whoever's account the money went to.</summary>
    Task<bool> HasReceivedPaymentsAsync(Guid organizationId, CancellationToken cancellationToken = default);

    Task<PaymentConnection?> GetByExternalAccountAsync(string externalAccountId, CancellationToken cancellationToken = default);

    void Insert(PaymentConnection connection);
}
