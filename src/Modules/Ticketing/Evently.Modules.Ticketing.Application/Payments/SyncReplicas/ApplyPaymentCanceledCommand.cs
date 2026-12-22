using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Domain.Payments;

namespace Evently.Modules.Ticketing.Application.Payments.SyncReplicas;

public sealed record ApplyPaymentCanceledCommand(
    Guid PaymentId,
    Guid OrderId,
    DateTime CanceledAtUtc) : ICommand;

internal sealed class ApplyPaymentCanceledCommandHandler(IOrderPaymentReplicaStore replicaStore)
    : ICommandHandler<ApplyPaymentCanceledCommand>
{
    public async Task<Result> Handle(ApplyPaymentCanceledCommand request, CancellationToken cancellationToken)
    {
        await replicaStore.MarkCanceledAsync(request.PaymentId, request.OrderId, request.CanceledAtUtc, cancellationToken);

        return Result.Success();
    }
}
