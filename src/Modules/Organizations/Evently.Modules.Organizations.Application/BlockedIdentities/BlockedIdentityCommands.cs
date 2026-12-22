using System.Data.Common;
using Dapper;
using Evently.Common.Application.Auditing;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Organizations.Application.Abstractions.Data;
using Evently.Modules.Organizations.Domain.BlockedIdentities;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Modules.Organizations.Application.BlockedIdentities;

public sealed record BlockedIdentityResponse(
    Guid Id,
    string Kind,
    string MaskedHint,
    Guid? SourceOrganizationId,
    string Reason,
    DateTime BlockedAtUtc,
    bool IsActive);

public sealed record GetBlockedIdentitiesQuery(bool ActiveOnly = true)
    : IQuery<IReadOnlyList<BlockedIdentityResponse>>;

public sealed record AddBlockedIdentityCommand(
    Guid ModeratorId,
    BlockedIdentityKind Kind,
    string RawValue,
    string Reason,
    Guid? SourceOrganizationId = null) : ICommand<BlockedIdentityResponse>;

public sealed record RemoveBlockedIdentityCommand(Guid ModeratorId, Guid Id) : ICommand;

internal sealed class AddBlockedIdentityCommandValidator : AbstractValidator<AddBlockedIdentityCommand>
{
    public AddBlockedIdentityCommandValidator()
    {
        RuleFor(x => x.RawValue).NotEmpty().MaximumLength(254);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(300);
    }
}

internal sealed class GetBlockedIdentitiesQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetBlockedIdentitiesQuery, IReadOnlyList<BlockedIdentityResponse>>
{
    public async Task<Result<IReadOnlyList<BlockedIdentityResponse>>> Handle(
        GetBlockedIdentitiesQuery request,
        CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT id AS Id,
                   CASE kind WHEN 0 THEN 'TaxId' WHEN 1 THEN 'BillingEmail' WHEN 2 THEN 'OwnerUserId' ELSE 'MerchantFingerprint' END AS Kind,
                   masked_hint AS MaskedHint, source_organization_id AS SourceOrganizationId,
                   reason AS Reason, blocked_at_utc AS BlockedAtUtc, is_active AS IsActive
            FROM organizations.blocked_identities
            WHERE (@ActiveOnly = FALSE OR is_active = TRUE)
            ORDER BY blocked_at_utc DESC
            LIMIT 200
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        List<BlockedIdentityResponse> rows = (await connection.QueryAsync<BlockedIdentityResponse>(
            new CommandDefinition(sql, new { request.ActiveOnly }, cancellationToken: cancellationToken))).AsList();

        return rows;
    }
}

internal sealed class AddBlockedIdentityCommandHandler(
    IBlockedIdentityRepository repository,
    IDateTimeProvider dateTimeProvider,
    [FromKeyedServices(AuditLogs.Organizations)] IAuditLog auditLog,
    IUnitOfWork unitOfWork)
    : ICommandHandler<AddBlockedIdentityCommand, BlockedIdentityResponse>
{
    public async Task<Result<BlockedIdentityResponse>> Handle(
        AddBlockedIdentityCommand request,
        CancellationToken cancellationToken)
    {
        DateTime utcNow = dateTimeProvider.UtcNow;
        var blocked = BlockedIdentity.Create(
            request.Kind,
            request.RawValue,
            request.SourceOrganizationId,
            request.Reason,
            request.ModeratorId,
            utcNow);

        repository.Insert(blocked);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await auditLog.RecordAsync(
            new AuditEntry(
                request.SourceOrganizationId,
                request.ModeratorId,
                "Console.BlockIdentity",
                blocked.Id,
                AuditOutcome.Succeeded,
                $"{request.Kind}:{blocked.MaskedHint}",
                utcNow),
            cancellationToken);

        return new BlockedIdentityResponse(
            blocked.Id,
            blocked.Kind.ToString(),
            blocked.MaskedHint,
            blocked.SourceOrganizationId,
            blocked.Reason,
            blocked.BlockedAtUtc,
            blocked.IsActive);
    }
}

internal sealed class RemoveBlockedIdentityCommandHandler(
    IBlockedIdentityRepository repository,
    IDateTimeProvider dateTimeProvider,
    [FromKeyedServices(AuditLogs.Organizations)] IAuditLog auditLog,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RemoveBlockedIdentityCommand>
{
    public async Task<Result> Handle(RemoveBlockedIdentityCommand request, CancellationToken cancellationToken)
    {
        BlockedIdentity? blocked = await repository.GetAsync(request.Id, cancellationToken);
        if (blocked is null)
        {
            return Result.Failure(BlockedIdentityErrors.NotFound(request.Id));
        }

        blocked.Deactivate();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await auditLog.RecordAsync(
            new AuditEntry(
                blocked.SourceOrganizationId,
                request.ModeratorId,
                "Console.UnblockIdentity",
                blocked.Id,
                AuditOutcome.Succeeded,
                blocked.MaskedHint,
                dateTimeProvider.UtcNow),
            cancellationToken);

        return Result.Success();
    }
}
