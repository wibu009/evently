using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Payments.IntegrationEvents.Payments;
using Evently.Modules.Ticketing.Application.Payments.SyncReplicas;
using MediatR;

namespace Evently.Modules.Ticketing.Presentation.Payments;

internal sealed class PaymentAttemptFailedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<PaymentAttemptFailedIntegrationEvent>
{
    public override async Task Handle(PaymentAttemptFailedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new ApplyPaymentAttemptFailedCommand(
                integrationEvent.PaymentId,
                integrationEvent.OrderId,
                integrationEvent.Reason,
                integrationEvent.Attempts),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(ApplyPaymentAttemptFailedCommand), result.Error);
        }
    }
}
