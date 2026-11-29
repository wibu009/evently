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
    IPaymentGatewayResolver gatewayResolver,
    ISender sender)
    : ICommandHandler<ReconcilePaymentCommand, PaymentStatusResponse>
{
    public async Task<Result<PaymentStatusResponse>> Handle(ReconcilePaymentCommand request, CancellationToken cancellationToken)
    {
        Payment? payment;

        if (request.TransactionReference is not null)
        {
            payment = await paymentRepository.GetByTransactionReferenceAsync(request.TransactionReference, request.PaymentConnectionId, cancellationToken);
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

        if (payment.TransactionReference is null)
        {
            // No gateway session yet: report what we have.
            return await sender.Send(
                new ApplyGatewayStateCommand(payment.Id, new GatewayPaymentState(GatewayPaymentStatus.AwaitingCustomer)),
                cancellationToken);
        }

        ResolvedPaymentGateway? resolved = await gatewayResolver.ResolveForPaymentAsync(
            payment.PaymentConnectionId,
            payment.Provider,
            cancellationToken);

        if (resolved is null || !string.Equals(payment.Provider, resolved.Provider, StringComparison.Ordinal))
        {
            return await sender.Send(
                new ApplyGatewayStateCommand(payment.Id, new GatewayPaymentState(GatewayPaymentStatus.AwaitingCustomer)),
                cancellationToken);
        }

        GatewayPaymentState state;
        try
        {
            state = await resolved.Gateway.GetStateAsync(payment.TransactionReference, cancellationToken);
        }
        catch (GatewayAuthenticationException exception)
        {
            if (payment.PaymentConnectionId is { } connectionId)
            {
                await gatewayResolver.MarkConnectionDegradedAsync(connectionId, exception.Message, cancellationToken);
            }

            return Result.Failure<PaymentStatusResponse>(PaymentErrors.ConnectionUnavailable);
        }
        catch (GatewayUnavailableException)
        {
            return Result.Failure<PaymentStatusResponse>(PaymentErrors.ConnectionUnavailable);
        }

        return await sender.Send(new ApplyGatewayStateCommand(payment.Id, state), cancellationToken);
    }
}
