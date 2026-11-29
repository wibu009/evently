namespace Evently.Modules.Ticketing.Domain.Payments;

public interface IPaymentConnectionRepository
{
    Task<PaymentConnection?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PaymentConnection>> GetByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);

    Task<PaymentConnection?> GetActiveForOrganizationAsync(Guid organizationId, string currency, CancellationToken cancellationToken = default);

    Task<bool> HasPublishedFutureEventsAsync(Guid organizationId, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>The live (not disabled) connection made for an account at the provider, e.g. a Stripe <c>acct_…</c>.</summary>
    Task<PaymentConnection?> GetByExternalAccountAsync(string externalAccountId, CancellationToken cancellationToken = default);

    void Insert(PaymentConnection connection);
}
