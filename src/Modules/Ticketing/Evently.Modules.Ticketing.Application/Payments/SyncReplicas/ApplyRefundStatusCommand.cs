using System.Data.Common;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Refunds;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Domain.Refunds;

namespace Evently.Modules.Ticketing.Application.Payments.SyncReplicas;

/// <summary>The money of a booked refund moved on: the bank sent it back, or the seller confirmed having paid it.</summary>
public sealed record ApplyRefundStatusCommand(Guid OrderId, Guid RefundId, bool SellerMustPay, bool PaidBySeller) : ICommand;

internal sealed class ApplyRefundStatusCommandHandler(
    OrderRefunder refunder,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ApplyRefundStatusCommand>
{
    public async Task<Result> Handle(ApplyRefundStatusCommand request, CancellationToken cancellationToken)
    {
        await using DbTransaction transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        RefundableOrder? current = await refunder.LockAsync(request.OrderId, cancellationToken);
        OrderRefund? refund = current?.Refunds.FirstOrDefault(r => r.Id == request.RefundId);
        if (refund is null)
        {
            // Its first message is still on the way.
            return Result.Failure(OrderRefundErrors.NotFound);
        }

        refund.UpdateMoney(request.SellerMustPay, request.PaidBySeller, dateTimeProvider.UtcNow);
        await refunder.CommitAsync(transaction, cancellationToken);

        return Result.Success();
    }
}

/// <summary>A chargeback was opened or decided. Nothing else is refunded while one is open.</summary>
public sealed record ApplyPaymentDisputeCommand(Guid PaymentId, bool IsOpen) : ICommand;

internal sealed class ApplyPaymentDisputeCommandHandler(IOrderPaymentReplicaStore replicaStore)
    : ICommandHandler<ApplyPaymentDisputeCommand>
{
    public async Task<Result> Handle(ApplyPaymentDisputeCommand request, CancellationToken cancellationToken)
    {
        await replicaStore.ApplyDisputeAsync(request.PaymentId, request.IsOpen, cancellationToken);

        return Result.Success();
    }
}
