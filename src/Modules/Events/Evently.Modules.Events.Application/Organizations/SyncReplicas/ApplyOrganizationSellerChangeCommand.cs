using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Organizations.SyncReplicas;

public sealed record ApplyOrganizationSellerChangeCommand(
    Guid OrganizationId,
    string OrganizationName,
    int EntityType,
    string LegalName,
    string CountryCode,
    string? TaxId,
    string Address,
    string BillingEmail,
    bool VatRegistered,
    string? AcceptedAgreementVersion,
    string TimeZone,
    DateTime ChangedAtUtc) : ICommand;

internal sealed class ApplyOrganizationSellerChangeCommandHandler(IOrganizationReplicaStore replicaStore)
    : ICommandHandler<ApplyOrganizationSellerChangeCommand>
{
    public async Task<Result> Handle(ApplyOrganizationSellerChangeCommand request, CancellationToken cancellationToken)
    {
        await replicaStore.UpdateSellerAsync(
            request.OrganizationId,
            request.OrganizationName,
            request.EntityType,
            request.LegalName,
            request.CountryCode,
            request.TaxId,
            request.Address,
            request.BillingEmail,
            request.VatRegistered,
            request.AcceptedAgreementVersion,
            request.TimeZone,
            request.ChangedAtUtc,
            cancellationToken);

        return Result.Success();
    }
}
