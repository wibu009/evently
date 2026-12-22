using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Abstractions.Data;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Application.Payments.ApplyGatewayState;
using Evently.Modules.Payments.Domain.Payments;
using MediatR;

namespace Evently.Modules.Payments.Application.Payments.CancelPaymentForOrder;

internal sealed class CancelPaymentForOrderCommandHandler(
    IPaymentRepository paymentRepository,
    IPaymentGatewayResolver gatewayResolver,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork,
    ISender sender)
    : ICommandHandler<CancelPaymentForOrderCommand, CancelPaymentForOrderResponse>
{
    public async Task<Result<CancelPaymentForOrderResponse>> Handle(
        CancelPaymentForOrderCommand request,
        CancellationToken cancellationToken)
    {
        Payment? payment = await paymentRepository.GetForOrderAsync(request.OrderId, cancellationToken);
        if (payment is null)
        {
            return new CancelPaymentForOrderResponse(CancelPaymentOutcome.NotFound);
        }

        if (payment.Status == PaymentStatus.Canceled)
        {
            return new CancelPaymentForOrderResponse(CancelPaymentOutcome.Canceled);
        }

        if (payment.Status == PaymentStatus.Succeeded)
        {
            return new CancelPaymentForOrderResponse(CancelPaymentOutcome.AlreadyPaid);
        }

        if (payment.TransactionReference is not null)
        {
            ResolvedPaymentGateway? resolved = await gatewayResolver.ResolveForPaymentAsync(
                payment.PaymentConnectionId,
                payment.Provider,
                cancellationToken);

            if (resolved is not null && string.Equals(resolved.Provider, payment.Provider, StringComparison.Ordinal))
            {
                GatewayPaymentState gatewayState;
                try
                {
                    gatewayState = await resolved.Gateway.CancelAsync(payment.TransactionReference, cancellationToken);
                }
                catch (GatewayAuthenticationException exception)
                {
                    if (payment.PaymentConnectionId is { } connectionId)
                    {
                        await gatewayResolver.MarkConnectionDegradedAsync(connectionId, exception.Message, cancellationToken);
                    }

                    return Result.Failure<CancelPaymentForOrderResponse>(PaymentErrors.ConnectionUnavailable);
                }
                catch (GatewayUnavailableException)
                {
                    return Result.Failure<CancelPaymentForOrderResponse>(PaymentErrors.ConnectionUnavailable);
                }

                if (gatewayState.Status == GatewayPaymentStatus.Succeeded)
                {
                    Result<PaymentStatusResponse> applied = await sender.Send(
                        new ApplyGatewayStateCommand(payment.Id, gatewayState),
                        cancellationToken);

                    return applied.IsFailure
                        ? Result.Failure<CancelPaymentForOrderResponse>(applied.Error)
                        : new CancelPaymentForOrderResponse(CancelPaymentOutcome.AlreadyPaid);
                }

                if (gatewayState.Status == GatewayPaymentStatus.Processing)
                {
                    return new CancelPaymentForOrderResponse(CancelPaymentOutcome.StillProcessing);
                }
            }
        }

        Result canceled = payment.Cancel(dateTimeProvider.UtcNow);
        if (canceled.IsFailure)
        {
            return Result.Failure<CancelPaymentForOrderResponse>(canceled.Error);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new CancelPaymentForOrderResponse(CancelPaymentOutcome.Canceled);
    }
}
