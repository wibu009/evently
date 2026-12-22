using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Domain.Payments;

namespace Evently.Modules.Ticketing.Application.Payments.SyncReplicas;

public sealed record ApplyPaymentConnectionChangedCommand(
    Guid ConnectionId,
    Guid OrganizationId,
    string Provider,
    int Mode,
    int Status,
    string SupportedCurrencies,
    bool SplitsPlatformFee,
    DateTime? ActiveFromUtc,
    DateTime ChangedAtUtc) : ICommand;

internal sealed class ApplyPaymentConnectionChangedCommandHandler(IPaymentConnectionReplicaStore store)
    : ICommandHandler<ApplyPaymentConnectionChangedCommand>
{
    public async Task<Result> Handle(ApplyPaymentConnectionChangedCommand request, CancellationToken cancellationToken)
    {
        await store.ApplyAsync(
            request.ConnectionId,
            request.OrganizationId,
            request.Provider,
            request.Mode,
            request.Status,
            request.SupportedCurrencies,
            request.SplitsPlatformFee,
            request.ActiveFromUtc,
            request.ChangedAtUtc,
            cancellationToken);

        return Result.Success();
    }
}
