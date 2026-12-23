using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Application.Payments.ApplyGatewayState;
using Evently.Modules.Payments.Application.Payments.SyncMoneyBack;
using Evently.Modules.Payments.Domain.Payments;
using MediatR;

namespace Evently.Modules.Payments.Application.Payments.ReconcilePayment;

internal sealed class ReconcilePaymentCommandHandler(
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
            payment = request.OrderId is null
                ? null
                : await paymentRepository.GetForOrderAsync(request.OrderId.Value, cancellationToken);

            if (payment is null || payment.CustomerId != request.CustomerId)
            {
                return Result.Failure<PaymentStatusResponse>(PaymentErrors.NotFoundForOrder(request.OrderId ?? Guid.Empty));
            }
        }

        if (payment.TransactionReference is null)
        {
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

            // A message about a payment that is already settled is about money going back.
            if (request.TransactionReference is not null && payment.Status == PaymentStatus.Succeeded)
            {
                GatewayMoneyBack moneyBack = await resolved.Gateway.GetMoneyBackAsync(payment.TransactionReference, cancellationToken);
                Result synced = await sender.Send(new SyncMoneyBackCommand(payment.Id, moneyBack), cancellationToken);
                if (synced.IsFailure)
                {
                    return Result.Failure<PaymentStatusResponse>(synced.Error);
                }
            }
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
