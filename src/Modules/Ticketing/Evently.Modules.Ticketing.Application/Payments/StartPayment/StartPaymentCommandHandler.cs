using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Application.Payments.ApplyGatewayState;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using MediatR;

namespace Evently.Modules.Ticketing.Application.Payments.StartPayment;

internal sealed class StartPaymentCommandHandler(
    IOrderRepository orderRepository,
    IPaymentRepository paymentRepository,
    IPaymentGateway paymentGateway,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork,
    ISender sender)
    : ICommandHandler<StartPaymentCommand, PaymentSessionResponse>
{
    public async Task<Result<PaymentSessionResponse>> Handle(StartPaymentCommand request, CancellationToken cancellationToken)
    {
        Order? order = await orderRepository.GetAsync(request.OrderId, cancellationToken);

        // Someone else's order reads exactly like a missing one.
        if (order is null || order.CustomerId != request.CustomerId)
        {
            return Result.Failure<PaymentSessionResponse>(OrderErrors.NotFound(request.OrderId));
        }

        if (order.Status != OrderStatus.Pending)
        {
            return Result.Failure<PaymentSessionResponse>(order.Status == OrderStatus.Paid ? OrderErrors.AlreadyPaid : PaymentErrors.SessionClosed);
        }

        if (order.PaymentDueUtc is not null && order.PaymentDueUtc <= dateTimeProvider.UtcNow)
        {
            return Result.Failure<PaymentSessionResponse>(PaymentErrors.SessionClosed);
        }

        Payment? payment = await paymentRepository.GetForOrderAsync(order.Id, cancellationToken);
        if (payment is null)
        {
            return Result.Failure<PaymentSessionResponse>(PaymentErrors.NotFoundForOrder(order.Id));
        }

        if (payment.Status != PaymentStatus.Pending)
        {
            return Result.Failure<PaymentSessionResponse>(PaymentErrors.SessionClosed);
        }

        if (!string.Equals(payment.Provider, paymentGateway.Provider, StringComparison.Ordinal))
        {
            return Result.Failure<PaymentSessionResponse>(PaymentErrors.ProviderMismatch(payment.Provider, paymentGateway.Provider));
        }

        GatewaySession session = await paymentGateway.OpenSessionAsync(
            new GatewaySessionRequest(
                payment.Id,
                order.Id,
                order.CustomerId,
                payment.TransactionReference,
                payment.Amount,
                payment.Currency,
                $"Evently order {order.Id}"),
            cancellationToken);

        Result attached = payment.AttachGatewayPayment(paymentGateway.Provider, session.TransactionReference);
        if (attached.IsFailure)
        {
            return Result.Failure<PaymentSessionResponse>(attached.Error);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // The customer may already have paid in another tab: record it right away.
        if (session.State.Status is GatewayPaymentStatus.Succeeded or GatewayPaymentStatus.Declined)
        {
            Result<PaymentStatusResponse> applied = await sender.Send(new ApplyGatewayStateCommand(payment.Id, session.State), cancellationToken);
            if (applied.IsFailure)
            {
                return Result.Failure<PaymentSessionResponse>(applied.Error);
            }
        }

        return new PaymentSessionResponse(
            payment.Id,
            order.Id,
            paymentGateway.Provider,
            session.ClientSecret,
            payment.Amount,
            payment.Currency,
            order.PaymentDueUtc,
            session.State.Status.ToString(),
            payment.FailedAttempts,
            payment.FailureReason);
    }
}
