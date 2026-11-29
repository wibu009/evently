namespace Evently.Modules.Events.Domain.Organizations;

public interface IOrganizationRepository
{
    Task<Organization?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Organization>> GetWithPendingInvitationAsync(string email, CancellationToken cancellationToken = default);

    void Insert(Organization organization);

    void InsertAgreementAcceptance(SellerAgreementAcceptance acceptance);
}
