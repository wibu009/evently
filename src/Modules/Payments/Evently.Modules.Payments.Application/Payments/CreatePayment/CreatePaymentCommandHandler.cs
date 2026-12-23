using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Abstractions.Data;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Domain.Payments;

namespace Evently.Modules.Payments.Application.Payments.CreatePayment;

internal sealed class CreatePaymentCommandHandler(
    IPaymentRepository paymentRepository,
    IPaymentGatewayResolver gatewayResolver,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreatePaymentCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreatePaymentCommand request, CancellationToken cancellationToken)
    {
        Payment? existing = await paymentRepository.GetForOrderAsync(request.OrderId, cancellationToken);
        if (existing is not null)
        {
            return existing.Id;
        }

        string? provider = request.Provider;
        Guid? connectionId = request.PaymentConnectionId;

        if (string.IsNullOrWhiteSpace(provider))
        {
            if (request.Amount <= decimal.Zero)
            {
                provider = PaymentProviders.None;
                connectionId = null;
            }
            else
            {
                ResolvedPaymentGateway? resolved = await gatewayResolver.ResolveForOrganizationAsync(
                    request.OrganizationId,
                    request.Currency,
                    cancellationToken);

                if (resolved is null)
                {
                    return Result.Failure<Guid>(PaymentErrors.ConnectionUnavailable);
                }

                provider = resolved.Provider;
                connectionId = resolved.ConnectionId;
            }
        }
        else
        {
            provider = PaymentProviders.FindKey(provider);
            if (provider is null)
            {
                return Result.Failure<Guid>(PaymentErrors.UnknownProvider);
            }
        }

        var payment = Payment.Create(
            request.OrderId,
            request.OrganizationId,
            request.CustomerId,
            request.Amount,
            request.Currency,
            provider,
            dateTimeProvider.UtcNow,
            request.PaymentDueUtc,
            connectionId,
            request.PlatformFeeCollected);

        paymentRepository.Insert(payment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return payment.Id;
    }
}
