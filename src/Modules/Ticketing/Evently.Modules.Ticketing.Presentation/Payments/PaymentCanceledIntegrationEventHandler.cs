using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Payments.IntegrationEvents.Payments;
using Evently.Modules.Ticketing.Application.Payments.SyncReplicas;
using MediatR;

namespace Evently.Modules.Ticketing.Presentation.Payments;

internal sealed class PaymentCanceledIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<PaymentCanceledIntegrationEvent>
{
    public override async Task Handle(PaymentCanceledIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new ApplyPaymentCanceledCommand(
                integrationEvent.PaymentId,
                integrationEvent.OrderId,
                integrationEvent.CanceledAtUtc),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(ApplyPaymentCanceledCommand), result.Error);
        }
    }
}
