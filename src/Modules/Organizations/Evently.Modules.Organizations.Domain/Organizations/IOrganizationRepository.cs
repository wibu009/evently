namespace Evently.Modules.Organizations.Domain.Organizations;

public interface IOrganizationRepository
{
    Task<Organization?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Organization>> GetWithPendingInvitationAsync(string email, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Organization>> GetWithDueOwnerExitsAsync(DateTime utcNow, int limit, CancellationToken cancellationToken = default);

    void Insert(Organization organization);

    Task<SellerAgreementAcceptance?> GetAgreementAcceptanceAsync(Guid acceptanceId, CancellationToken cancellationToken = default);

    void InsertAgreementAcceptance(SellerAgreementAcceptance acceptance);
}
