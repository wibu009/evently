using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Payments.Application.Abstractions.Data;
using Evently.Modules.Payments.Application.Abstractions.Organizations;
using Evently.Modules.Payments.Domain.Payments;
using FluentValidation;

namespace Evently.Modules.Payments.Application.Payments.ConfirmSellerRefund;

/// <summary>The organizer's finance team confirms having paid a buyer the gateway could not refund.</summary>
public sealed record ConfirmSellerRefundCommand(Guid ActorId, Guid PaymentId, Guid RefundId) : ICommand, IPaymentScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageFinance;
}

internal sealed class ConfirmSellerRefundCommandValidator : AbstractValidator<ConfirmSellerRefundCommand>
{
    public ConfirmSellerRefundCommandValidator()
    {
        RuleFor(x => x.PaymentId).NotEmpty();
        RuleFor(x => x.RefundId).NotEmpty();
    }
}

internal sealed class ConfirmSellerRefundCommandHandler(
    IPaymentRefundRepository refundRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ConfirmSellerRefundCommand>
{
    public async Task<Result> Handle(ConfirmSellerRefundCommand request, CancellationToken cancellationToken)
    {
        PaymentRefund? refund = await refundRepository.GetAsync(request.RefundId, cancellationToken);

        // The access check covered the payment only: a refund of another payment looks like a missing one.
        if (refund is null || refund.PaymentId != request.PaymentId)
        {
            return Result.Failure(PaymentErrors.RefundNotFound);
        }

        Result confirmed = refund.ConfirmPaidBySeller(dateTimeProvider.UtcNow);
        if (confirmed.IsFailure)
        {
            return confirmed;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
