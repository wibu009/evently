using Evently.Modules.Events.Domain.Organizations;
using Evently.Modules.Events.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Events.Infrastructure.Organizations;

internal sealed class OrganizationRepository(EventsDbContext context) : IOrganizationRepository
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

    public void Insert(Organization organization) => context.Organizations.Add(organization);

    public void InsertAgreementAcceptance(SellerAgreementAcceptance acceptance) => context.SellerAgreementAcceptances.Add(acceptance);
}
