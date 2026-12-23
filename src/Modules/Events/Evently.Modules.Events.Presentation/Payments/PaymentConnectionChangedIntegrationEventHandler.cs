using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Payments.SyncReplicas;
using Evently.Modules.Payments.IntegrationEvents.Payments;
using MediatR;

namespace Evently.Modules.Events.Presentation.Payments;

internal sealed class PaymentConnectionChangedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<PaymentConnectionChangedIntegrationEvent>
{
    public override async Task Handle(
        PaymentConnectionChangedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new ApplyPaymentConnectionChangeCommand(
                integrationEvent.ConnectionId,
                integrationEvent.OrganizationId,
                integrationEvent.Status,
                integrationEvent.SupportedCurrencies,
                integrationEvent.OccurredOnUtc),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(ApplyPaymentConnectionChangeCommand), result.Error);
        }
    }
}
