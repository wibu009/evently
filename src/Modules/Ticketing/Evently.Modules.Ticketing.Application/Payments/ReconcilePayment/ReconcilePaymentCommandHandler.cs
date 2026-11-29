using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Application.Payments.ApplyGatewayState;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using MediatR;

namespace Evently.Modules.Ticketing.Application.Payments.ReconcilePayment;

internal sealed class ReconcilePaymentCommandHandler(
    IOrderRepository orderRepository,
    IPaymentRepository paymentRepository,
    IPaymentGateway paymentGateway,
    ISender sender)
    : ICommandHandler<ReconcilePaymentCommand, PaymentStatusResponse>
{
    public async Task<Result<PaymentStatusResponse>> Handle(ReconcilePaymentCommand request, CancellationToken cancellationToken)
    {
        Payment? payment;

        if (request.TransactionReference is not null)
        {
            payment = await paymentRepository.GetByTransactionReferenceAsync(request.TransactionReference, cancellationToken);
            if (payment is null)
            {
                return Result.Failure<PaymentStatusResponse>(PaymentErrors.NotFoundByReference);
            }
        }
        else
        {
            Order? order = request.OrderId is null ? null : await orderRepository.GetAsync(request.OrderId.Value, cancellationToken);
            if (order is null || order.CustomerId != request.CustomerId)
            {
                return Result.Failure<PaymentStatusResponse>(OrderErrors.NotFound(request.OrderId ?? Guid.Empty));
            }

            payment = await paymentRepository.GetForOrderAsync(order.Id, cancellationToken);
            if (payment is null)
            {
                return Result.Failure<PaymentStatusResponse>(PaymentErrors.NotFoundForOrder(order.Id));
            }
        }

        if (payment.TransactionReference is null ||
            !string.Equals(payment.Provider, paymentGateway.Provider, StringComparison.Ordinal))
        {
            // No gateway session yet (or another gateway's payment): report what we have.
            return await sender.Send(
                new ApplyGatewayStateCommand(payment.Id, new GatewayPaymentState(GatewayPaymentStatus.AwaitingCustomer)),
                cancellationToken);
        }

        GatewayPaymentState state = await paymentGateway.GetStateAsync(payment.TransactionReference, cancellationToken);

        return await sender.Send(new ApplyGatewayStateCommand(payment.Id, state), cancellationToken);
    }
}
