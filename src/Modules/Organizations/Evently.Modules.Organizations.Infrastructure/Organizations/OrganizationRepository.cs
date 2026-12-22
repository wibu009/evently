using Evently.Modules.Organizations.Domain.Organizations;
using Evently.Modules.Organizations.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Organizations.Infrastructure.Organizations;

internal sealed class OrganizationRepository(OrganizationsDbContext context) : IOrganizationRepository
{
    public async Task<Organization?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        await context.Organizations.Include(o => o.Members).SingleOrDefaultAsync(o => o.Id == id, cancellationToken);

    public async Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken = default) =>
        await context.Organizations.AnyAsync(o => o.Slug == slug, cancellationToken);

    public async Task<IReadOnlyList<Organization>> GetWithPendingInvitationAsync(string email, CancellationToken cancellationToken = default) =>
        await context.Organizations
            .Include(o => o.Members)
            .Where(o => o.Members.Any(m => m.Email == email && m.UserId == null))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Organization>> GetWithDueOwnerExitsAsync(DateTime utcNow, int limit, CancellationToken cancellationToken = default) =>
        await context.Organizations
            .Include(o => o.Members)
            .Where(o => o.Members.Any(m => m.OwnerExitAtUtc <= utcNow))
            .OrderBy(o => o.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);

    public void Insert(Organization organization) => context.Organizations.Add(organization);

    public Task<SellerAgreementAcceptance?> GetAgreementAcceptanceAsync(Guid acceptanceId, CancellationToken cancellationToken = default) =>
        context.SellerAgreementAcceptances.SingleOrDefaultAsync(a => a.Id == acceptanceId, cancellationToken);

    public void InsertAgreementAcceptance(SellerAgreementAcceptance acceptance) => context.SellerAgreementAcceptances.Add(acceptance);
}
