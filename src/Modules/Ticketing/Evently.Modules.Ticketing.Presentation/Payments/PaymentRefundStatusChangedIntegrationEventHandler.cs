using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Payments.IntegrationEvents.Payments;
using Evently.Modules.Ticketing.Application.Payments.SyncReplicas;
using MediatR;

namespace Evently.Modules.Ticketing.Presentation.Payments;

internal sealed class PaymentRefundStatusChangedIntegrationEventHandler(ISender sender) : IntegrationEventHandler<PaymentRefundStatusChangedIntegrationEvent>
{
    public override async Task Handle(PaymentRefundStatusChangedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new ApplyRefundStatusCommand(
                integrationEvent.OrderId,
                integrationEvent.RefundId,
                SellerMustPay: integrationEvent.Status == PaymentRefundState.SellerMustPay,
                PaidBySeller: integrationEvent.Status == PaymentRefundState.SellerPaid),
            cancellationToken);
        if (result.IsFailure)
        {
            throw new EventlyException(nameof(ApplyRefundStatusCommand), result.Error);
        }
    }
}
