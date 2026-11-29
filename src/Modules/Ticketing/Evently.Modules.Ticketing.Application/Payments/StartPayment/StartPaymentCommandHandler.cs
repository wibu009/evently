using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Application.Payments.ApplyGatewayState;
using Evently.Modules.Ticketing.Application.Tickets.Transfers;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using MediatR;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Application.Payments.StartPayment;

internal sealed class StartPaymentCommandHandler(
    IOrderRepository orderRepository,
    IPaymentRepository paymentRepository,
    ISellerStore sellerStore,
    IPaymentGatewayResolver gatewayResolver,
    IOptions<TransferOptions> transferOptions,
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

        ResolvedPaymentGateway? resolved = await gatewayResolver.ResolveForPaymentAsync(
            payment.PaymentConnectionId,
            payment.Provider,
            cancellationToken);

        if (resolved is null)
        {
            return Result.Failure<PaymentSessionResponse>(PaymentErrors.ConnectionUnavailable);
        }

        if (!string.Equals(payment.Provider, resolved.Provider, StringComparison.Ordinal))
        {
            return Result.Failure<PaymentSessionResponse>(PaymentErrors.ProviderMismatch(payment.Provider, resolved.Provider));
        }

        string baseUrl = transferOptions.Value.StorefrontUrl.TrimEnd('/');
        string returnUrl = $"{baseUrl}/orders/{order.Id}?payment=returned";
        string cancelUrl = $"{baseUrl}/orders/{order.Id}?payment=canceled";

        GatewaySession session;
        try
        {
            session = await resolved.Gateway.OpenSessionAsync(
                new GatewaySessionRequest(
                    payment.Id,
                    order.Id,
                    order.CustomerId,
                    payment.TransactionReference,
                    payment.Amount,
                    payment.Currency,
                    $"Evently order {order.Id}",
                    returnUrl,
                    cancelUrl,
                    payment.PlatformFeeCollected ?? 0),
                cancellationToken);
        }
        catch (GatewayAuthenticationException exception)
        {
            if (payment.PaymentConnectionId is { } connectionId)
            {
                await gatewayResolver.MarkConnectionDegradedAsync(connectionId, exception.Message, cancellationToken);
            }

            return Result.Failure<PaymentSessionResponse>(PaymentErrors.ConnectionUnavailable);
        }
        catch (GatewayUnavailableException)
        {
            return Result.Failure<PaymentSessionResponse>(PaymentErrors.ConnectionUnavailable);
        }

        Result attached = payment.AttachGatewayPayment(
            resolved.Provider,
            session.TransactionReference,
            session.CheckoutUrl,
            session.QrCodeData);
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

        SellerSnapshot? seller = await sellerStore.GetAsync(order.OrganizationId, cancellationToken);

        return new PaymentSessionResponse(
            payment.Id,
            order.Id,
            resolved.Provider,
            session.ClientSecret,
            payment.Amount,
            payment.Currency,
            order.PaymentDueUtc,
            session.State.Status.ToString(),
            payment.FailedAttempts,
            payment.FailureReason,
            resolved.PublishableKey,
            payment.CheckoutUrl,
            payment.QrCodeData,
            resolved.TestMode,
            resolved.DirectToSeller,
            seller?.LegalName,
            resolved.ConnectedAccountId);
    }
}
