using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Abstractions.Data;
using Evently.Modules.Payments.Application.Abstractions.Organizations;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Application.Payments.ApplyGatewayState;
using Evently.Modules.Payments.Domain.Payments;
using MediatR;

namespace Evently.Modules.Payments.Application.Payments.StartPayment;

internal sealed class StartPaymentCommandHandler(
    IPaymentRepository paymentRepository,
    ISellerStore sellerStore,
    IPaymentGatewayResolver gatewayResolver,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork,
    ISender sender)
    : ICommandHandler<StartPaymentCommand, PaymentSessionResponse>
{
    public async Task<Result<PaymentSessionResponse>> Handle(StartPaymentCommand request, CancellationToken cancellationToken)
    {
        Payment? payment = await paymentRepository.GetForOrderAsync(request.OrderId, cancellationToken);

        // Someone else's order reads exactly like a missing one.
        if (payment is null || payment.CustomerId != request.CustomerId)
        {
            return Result.Failure<PaymentSessionResponse>(PaymentErrors.NotFoundForOrder(request.OrderId));
        }

        if (payment.Status != PaymentStatus.Pending)
        {
            return Result.Failure<PaymentSessionResponse>(PaymentErrors.SessionClosed);
        }

        if (payment.PaymentDueUtc is not null && payment.PaymentDueUtc <= dateTimeProvider.UtcNow)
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

        string baseUrl = gatewayResolver.StorefrontUrl.TrimEnd('/');
        string returnUrl = $"{baseUrl}/orders/{payment.OrderId}?payment=returned";
        string cancelUrl = $"{baseUrl}/orders/{payment.OrderId}?payment=canceled";

        GatewaySession session;
        try
        {
            session = await resolved.Gateway.OpenSessionAsync(
                new GatewaySessionRequest(
                    payment.Id,
                    payment.OrderId,
                    payment.CustomerId,
                    payment.TransactionReference,
                    payment.Amount,
                    payment.Currency,
                    $"Evently order {payment.OrderId}",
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

        SellerSnapshot? seller = await sellerStore.GetAsync(payment.OrganizationId, cancellationToken);

        return new PaymentSessionResponse(
            payment.Id,
            payment.OrderId,
            resolved.Provider,
            session.ClientSecret,
            payment.Amount,
            payment.Currency,
            payment.PaymentDueUtc,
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
