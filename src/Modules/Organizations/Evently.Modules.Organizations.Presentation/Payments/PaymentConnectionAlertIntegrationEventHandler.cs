using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Organizations.Application.Organizations.Alerts;
using Evently.Modules.Payments.IntegrationEvents.Payments;
using MediatR;

namespace Evently.Modules.Organizations.Presentation.Payments;

internal sealed class PaymentConnectionAlertIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<PaymentConnectionAlertIntegrationEvent>
{
    public override async Task Handle(PaymentConnectionAlertIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new AlertPaymentConnectionChangedCommand(
                integrationEvent.OrganizationId,
                integrationEvent.Alert,
                integrationEvent.DisplayLabel,
                integrationEvent.ActiveFromUtc,
                integrationEvent.OccurredOnUtc),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(AlertPaymentConnectionChangedCommand), result.Error);
        }
    }
}
