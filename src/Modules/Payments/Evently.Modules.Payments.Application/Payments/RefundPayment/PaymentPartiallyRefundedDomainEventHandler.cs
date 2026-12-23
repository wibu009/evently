using Evently.Common.Application.Exceptions;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Payments.ExecuteRefund;
using Evently.Modules.Payments.Domain.Payments;
using MediatR;

namespace Evently.Modules.Payments.Application.Payments.RefundPayment;

internal sealed class PaymentPartiallyRefundedDomainEventHandler(ISender sender) : DomainEventHandler<PaymentPartiallyRefundedDomainEvent>
{
    public override async Task Handle(PaymentPartiallyRefundedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new ExecuteRefundCommand(domainEvent.PaymentId, domainEvent.RefundId, domainEvent.RefundAmount),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(ExecuteRefundCommand), result.Error);
        }
    }
}
