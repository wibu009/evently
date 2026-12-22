using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Application.Abstractions.Data;
using Evently.Modules.Organizations.Domain.BlockedIdentities;
using Evently.Modules.Organizations.Domain.Events;
using Evently.Modules.Organizations.Domain.Organizations;

namespace Evently.Modules.Organizations.Application.Events;

public sealed record SyncOrganizationEventCommand(
    Guid EventId,
    Guid? OrganizationId,
    int Status,
    DateTime? StartAtUtc,
    DateTime? EndAtUtc,
    DateTime ChangedAtUtc) : ICommand<Guid?>;

internal sealed class SyncOrganizationEventCommandHandler(IOrganizationEventReplicaStore replicaStore)
    : ICommandHandler<SyncOrganizationEventCommand, Guid?>
{
    public async Task<Result<Guid?>> Handle(SyncOrganizationEventCommand request, CancellationToken cancellationToken) =>
        await replicaStore.UpsertAsync(
            request.EventId,
            request.OrganizationId,
            request.Status,
            request.StartAtUtc,
            request.EndAtUtc,
            request.ChangedAtUtc,
            cancellationToken);
}

public sealed record ApplyEventTakedownEnforcementCommand(
    Guid EventId,
    Guid? OrganizationId,
    Guid ModeratorId,
    string ReasonCode,
    bool SuspendOrganization,
    bool BlacklistIdentities,
    DateTime OccurredAtUtc) : ICommand;

internal sealed class ApplyEventTakedownEnforcementCommandHandler(
    IOrganizationRepository organizationRepository,
    IOrganizationEventReplicaStore eventReplicaStore,
    IBlockedIdentityRepository blockedIdentityRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ApplyEventTakedownEnforcementCommand>
{
    public async Task<Result> Handle(ApplyEventTakedownEnforcementCommand request, CancellationToken cancellationToken)
    {
        if (!request.SuspendOrganization && !request.BlacklistIdentities)
        {
            return Result.Success();
        }

        Guid? orgId = request.OrganizationId ?? await eventReplicaStore.UpsertAsync(
            request.EventId,
            organizationId: null,
            status: 4,
            startAtUtc: null,
            endAtUtc: null,
            request.OccurredAtUtc,
            cancellationToken);

        if (orgId is null)
        {
            return Result.Success();
        }

        Organization? organization = await organizationRepository.GetAsync(orgId.Value, cancellationToken);
        if (organization is null)
        {
            return Result.Success();
        }

        if (request.SuspendOrganization && organization.Status != OrganizationStatus.Suspended)
        {
            _ = organization.Suspend($"Policy takedown on event {request.EventId}: {request.ReasonCode}", request.OccurredAtUtc);
        }

        if (request.BlacklistIdentities)
        {
            string reason = $"Takedown ({request.ReasonCode}) on event {request.EventId}";
            await BlockIfNewAsync(BlockedIdentityKind.BillingEmail, organization.Seller?.BillingEmail, organization.Id, reason, request.ModeratorId, request.OccurredAtUtc, cancellationToken);
            await BlockIfNewAsync(BlockedIdentityKind.TaxId, organization.Seller?.TaxId, organization.Id, reason, request.ModeratorId, request.OccurredAtUtc, cancellationToken);

            foreach (OrganizationMember owner in organization.Members.Where(m => m.Role == OrganizationRole.Owner && m.UserId is not null))
            {
                await BlockIfNewAsync(BlockedIdentityKind.OwnerUserId, owner.UserId!.Value.ToString(), organization.Id, reason, request.ModeratorId, request.OccurredAtUtc, cancellationToken);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private async Task BlockIfNewAsync(
        BlockedIdentityKind kind,
        string? rawValue,
        Guid organizationId,
        string reason,
        Guid moderatorId,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return;
        }

        if (!await blockedIdentityRepository.IsBlockedAsync(kind, rawValue, cancellationToken))
        {
            blockedIdentityRepository.Insert(BlockedIdentity.Create(kind, rawValue, organizationId, reason, moderatorId, utcNow));
        }
    }
}
