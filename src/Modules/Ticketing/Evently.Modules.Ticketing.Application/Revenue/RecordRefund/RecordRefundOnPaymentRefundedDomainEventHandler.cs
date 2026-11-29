using Evently.Common.Application.Exceptions;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Domain.Payments;
using MediatR;

namespace Evently.Modules.Ticketing.Application.Revenue.RecordRefund;

internal sealed class RecordRefundOnPaymentRefundedDomainEventHandler(ISender sender) : DomainEventHandler<PaymentRefundedDomainEvent>
{
    public override async Task Handle(PaymentRefundedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new RecordRefundCommand(domainEvent.PaymentId, domainEvent.RefundId, domainEvent.RefundAmount, IsFinal: true),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(RecordRefundCommand), result.Error);
        }
    }
}
