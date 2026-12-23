using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Payments.IntegrationEvents.Payments;
using Evently.Modules.Ticketing.Application.Payments.SyncReplicas;
using MediatR;

namespace Evently.Modules.Ticketing.Presentation.Payments;

internal sealed class PaymentDisputeChangedIntegrationEventHandler(ISender sender) : IntegrationEventHandler<PaymentDisputeChangedIntegrationEvent>
{
    public override async Task Handle(PaymentDisputeChangedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new ApplyPaymentDisputeCommand(integrationEvent.PaymentId, integrationEvent.IsOpen),
            cancellationToken);
        if (result.IsFailure)
        {
            throw new EventlyException(nameof(ApplyPaymentDisputeCommand), result.Error);
        }
    }
}
