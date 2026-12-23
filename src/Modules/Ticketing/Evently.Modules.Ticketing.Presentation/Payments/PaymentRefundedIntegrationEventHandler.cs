using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Payments.IntegrationEvents.Payments;
using Evently.Modules.Ticketing.Application.Payments.SyncReplicas;
using MediatR;

namespace Evently.Modules.Ticketing.Presentation.Payments;

internal sealed class PaymentRefundedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<PaymentRefundedIntegrationEvent>
{
    public override async Task Handle(PaymentRefundedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new ApplyPaymentRefundedCommand(
                integrationEvent.PaymentId,
                integrationEvent.OrderId,
                integrationEvent.RefundId,
                integrationEvent.RefundAmount,
                integrationEvent.TotalAmountRefunded,
                integrationEvent.IsFullyRefunded,
                integrationEvent.RefundedAtUtc,
                integrationEvent.RefundStatus == PaymentRefundState.SellerMustPay,
                integrationEvent.RefundSource switch
                {
                    PaymentRefundState.FromProvider => RefundSource.Gateway,
                    PaymentRefundState.FromDispute => RefundSource.Dispute,
                    _ => RefundSource.Evently
                }),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(ApplyPaymentRefundedCommand), result.Error);
        }
    }
}
