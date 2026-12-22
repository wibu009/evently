using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Organizations.SyncReplicas;

public sealed record ApplySellerAgreementAcceptanceCommand(
    Guid AcceptanceId,
    Guid OrganizationId,
    string Version,
    string AgreementTextSha256,
    Guid AcceptedBy,
    DateTime AcceptedAtUtc,
    string? ClientIp,
    string? UserAgent,
    string SellerSnapshotJson) : ICommand;

internal sealed class ApplySellerAgreementAcceptanceCommandHandler(IOrganizationReplicaStore replicaStore)
    : ICommandHandler<ApplySellerAgreementAcceptanceCommand>
{
    public async Task<Result> Handle(ApplySellerAgreementAcceptanceCommand request, CancellationToken cancellationToken)
    {
        await replicaStore.InsertSellerAgreementAsync(
            request.AcceptanceId,
            request.OrganizationId,
            request.Version,
            request.AgreementTextSha256,
            request.AcceptedBy,
            request.AcceptedAtUtc,
            request.ClientIp,
            request.UserAgent,
            request.SellerSnapshotJson,
            cancellationToken);

        return Result.Success();
    }
}
