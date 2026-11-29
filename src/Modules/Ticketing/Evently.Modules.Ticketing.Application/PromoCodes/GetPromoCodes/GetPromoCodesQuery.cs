using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;

namespace Evently.Modules.Ticketing.Application.PromoCodes.GetPromoCodes;

public sealed record GetPromoCodesQuery(Guid ActorId, Guid OrganizationId, int Page, int PageSize)
    : IQuery<GetPromoCodesResponse>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManagePromotions;
}
