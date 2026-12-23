using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;

namespace Evently.Modules.Events.Application.Events.ChangeEventCurrency;

/// <summary>Sells a draft event, and all its tiers, in another currency. Prices keep their numbers: nothing is converted.</summary>
public sealed record ChangeEventCurrencyCommand(Guid ActorId, Guid EventId, string Currency) : ICommand, IEventScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageEvents;
}
