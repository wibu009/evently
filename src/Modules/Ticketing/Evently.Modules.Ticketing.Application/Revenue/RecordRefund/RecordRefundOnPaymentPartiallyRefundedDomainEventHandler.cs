using Evently.Common.Application.Exceptions;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Domain.Payments;
using MediatR;

namespace Evently.Modules.Ticketing.Application.Revenue.RecordRefund;

internal sealed class RecordRefundOnPaymentPartiallyRefundedDomainEventHandler(ISender sender) : DomainEventHandler<PaymentPartiallyRefundedDomainEvent>
{
    public override async Task Handle(PaymentPartiallyRefundedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new RecordRefundCommand(domainEvent.PaymentId, domainEvent.RefundId, domainEvent.RefundAmount, IsFinal: false),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(RecordRefundCommand), result.Error);
        }
    }
}
