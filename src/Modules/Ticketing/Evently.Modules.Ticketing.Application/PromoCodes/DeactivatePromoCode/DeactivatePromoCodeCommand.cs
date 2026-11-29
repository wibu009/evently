using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;

namespace Evently.Modules.Ticketing.Application.PromoCodes.DeactivatePromoCode;

public sealed record DeactivatePromoCodeCommand(Guid ActorId, Guid PromoCodeId) : ICommand, IPromoCodeScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManagePromotions;
}
