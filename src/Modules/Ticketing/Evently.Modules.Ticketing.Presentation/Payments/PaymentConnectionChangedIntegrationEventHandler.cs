using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Payments.IntegrationEvents.Payments;
using Evently.Modules.Ticketing.Application.Payments.SyncReplicas;
using MediatR;

namespace Evently.Modules.Ticketing.Presentation.Payments;

internal sealed class PaymentConnectionChangedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<PaymentConnectionChangedIntegrationEvent>
{
    public override async Task Handle(PaymentConnectionChangedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new ApplyPaymentConnectionChangedCommand(
                integrationEvent.ConnectionId,
                integrationEvent.OrganizationId,
                integrationEvent.Provider,
                integrationEvent.Mode,
                integrationEvent.Status,
                integrationEvent.SupportedCurrencies,
                integrationEvent.SplitsPlatformFee,
                integrationEvent.ActiveFromUtc,
                integrationEvent.OccurredOnUtc),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(ApplyPaymentConnectionChangedCommand), result.Error);
        }
    }
}
