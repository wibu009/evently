using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Payments.IntegrationEvents.Payments;
using Evently.Modules.Ticketing.Application.Payments.SyncReplicas;
using MediatR;

namespace Evently.Modules.Ticketing.Presentation.Payments;

internal sealed class PaymentSucceededIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<PaymentSucceededIntegrationEvent>
{
    public override async Task Handle(PaymentSucceededIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new ApplyPaymentSucceededCommand(
                integrationEvent.PaymentId,
                integrationEvent.OrderId,
                integrationEvent.Provider,
                integrationEvent.PaymentConnectionId,
                integrationEvent.TransactionReference,
                integrationEvent.Amount,
                integrationEvent.PlatformFeeCollected,
                integrationEvent.Currency,
                integrationEvent.PaidAtUtc),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(ApplyPaymentSucceededCommand), result.Error);
        }
    }
}
