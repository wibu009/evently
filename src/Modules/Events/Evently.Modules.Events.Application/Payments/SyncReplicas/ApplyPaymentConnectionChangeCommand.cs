using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Abstractions.Payments;

namespace Evently.Modules.Events.Application.Payments.SyncReplicas;

/// <summary>Sent by the integration event consumer only: no endpoint maps it.</summary>
public sealed record ApplyPaymentConnectionChangeCommand(
    Guid ConnectionId,
    Guid OrganizationId,
    int Status,
    string SupportedCurrencies,
    DateTime ChangedAtUtc) : ICommand;

internal sealed class ApplyPaymentConnectionChangeCommandHandler(IPaymentConnectionReplicaStore store)
    : ICommandHandler<ApplyPaymentConnectionChangeCommand>
{
    public async Task<Result> Handle(ApplyPaymentConnectionChangeCommand request, CancellationToken cancellationToken)
    {
        await store.ApplyAsync(
            request.ConnectionId,
            request.OrganizationId,
            request.Status,
            request.SupportedCurrencies,
            request.ChangedAtUtc,
            cancellationToken);

        return Result.Success();
    }
}
