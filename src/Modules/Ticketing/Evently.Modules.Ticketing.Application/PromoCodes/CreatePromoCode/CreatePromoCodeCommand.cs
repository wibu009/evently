using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;

namespace Evently.Modules.Ticketing.Application.PromoCodes.CreatePromoCode;

public sealed record CreatePromoCodeCommand(
    Guid ActorId,
    Guid OrganizationId,
    string Code,
    int DiscountType,
    decimal DiscountValue,
    string Currency,
    int? MaxRedemptions,
    DateTime? ValidFromUtc,
    DateTime? ValidUntilUtc) : ICommand<Guid>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManagePromotions;
}
