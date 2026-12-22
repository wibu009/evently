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
    private const int PercentageDiscount = 0;
    private const decimal LargePercentage = 50m;

    public OrganizationCapability RequiredCapability => OrganizationCapability.ManagePromotions;

    /// <summary>Half the price or more. A fixed amount counts too: it can be more than the ticket costs.</summary>
    public bool IsLargeDiscount => DiscountType != PercentageDiscount || DiscountValue >= LargePercentage;
}
