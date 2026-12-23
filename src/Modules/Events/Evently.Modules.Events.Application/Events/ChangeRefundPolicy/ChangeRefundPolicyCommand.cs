using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Common.Domain.Refunds;
using Evently.Modules.Events.Application.Abstractions.Organizations;

namespace Evently.Modules.Events.Application.Events.ChangeRefundPolicy;

public sealed record ChangeRefundPolicyCommand(Guid ActorId, Guid EventId, RefundPolicy RefundPolicy) : ICommand, IEventScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageEvents;
}
