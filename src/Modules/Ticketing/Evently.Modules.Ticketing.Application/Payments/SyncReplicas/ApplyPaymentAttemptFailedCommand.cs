using Evently.Common.Application.Clock;
using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;

namespace Evently.Modules.Ticketing.Application.Payments.SyncReplicas;

public sealed record ApplyPaymentAttemptFailedCommand(
    Guid PaymentId,
    Guid OrderId,
    string Reason,
    int Attempts) : ICommand;

internal sealed class ApplyPaymentAttemptFailedCommandHandler(
    IOrderPaymentReplicaStore replicaStore,
    IDateTimeProvider dateTimeProvider,
    IEventBus eventBus)
    : ICommandHandler<ApplyPaymentAttemptFailedCommand>
{
    public async Task<Result> Handle(ApplyPaymentAttemptFailedCommand request, CancellationToken cancellationToken)
    {
        await replicaStore.RecordAttemptFailedAsync(
            request.PaymentId,
            request.OrderId,
            request.Reason,
            request.Attempts,
            cancellationToken);

        await eventBus.PublishAsync(
            new OrderPaymentAttemptFailedIntegrationEvent(
                Guid.CreateVersion7(),
                dateTimeProvider.UtcNow,
                request.OrderId,
                request.PaymentId,
                request.Reason,
                request.Attempts),
            cancellationToken);

        return Result.Success();
    }
}
