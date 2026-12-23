using System.Data.Common;
using Dapper;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Money;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Domain.Revenue;
using FluentValidation;

namespace Evently.Modules.Ticketing.Application.Revenue.FeeAccounts;

internal sealed class TopUpFeeCreditsCommandValidator : AbstractValidator<TopUpFeeCreditsCommand>
{
    public TopUpFeeCreditsCommandValidator()
    {
        RuleFor(x => x.OrganizationId).NotEmpty();
        RuleFor(x => x.Currency).NotEmpty().Length(3);
        RuleFor(x => x.Amount)
            .GreaterThan(decimal.Zero)
            .Must((command, amount) => Currencies.IsExact(amount, command.Currency))
            .WithMessage("The amount has more decimals than the currency allows");
        RuleFor(x => x.Reference).NotEmpty().MaximumLength(120);
    }
}

internal sealed class RecordFeeSettlementCommandValidator : AbstractValidator<RecordFeeSettlementCommand>
{
    public RecordFeeSettlementCommandValidator()
    {
        RuleFor(x => x.OrganizationId).NotEmpty();
        RuleFor(x => x.Currency).NotEmpty().Length(3);
        RuleFor(x => x.Amount)
            .GreaterThan(decimal.Zero)
            .Must((command, amount) => Currencies.IsExact(amount, command.Currency))
            .WithMessage("The amount has more decimals than the currency allows");
        RuleFor(x => x.Reference).NotEmpty().MaximumLength(120);
    }
}

internal sealed class GetOrganizationFeeAccountQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetOrganizationFeeAccountQuery, OrganizationFeeAccountOverviewResponse>
{
    public async Task<Result<OrganizationFeeAccountOverviewResponse>> Handle(
        GetOrganizationFeeAccountQuery request,
        CancellationToken cancellationToken)
    {
        const string accountsSql =
            """
            SELECT id AS Id, organization_id AS OrganizationId, currency AS Currency,
                   CASE billing_mode WHEN 0 THEN 'MonthlyInvoice' ELSE 'PrepaidCredits' END AS BillingMode,
                   credit_balance AS CreditBalance, unpaid_fee_balance AS UnpaidFeeBalance,
                   grace_period_ends_at_utc AS GracePeriodEndsAtUtc, billing_blocked AS BillingBlocked,
                   updated_at_utc AS UpdatedAtUtc
            FROM ticketing.seller_fee_accounts
            WHERE organization_id = @OrganizationId
            ORDER BY currency
            """;

        const string settlementsSql =
            """
            SELECT id AS Id, organization_id AS OrganizationId, currency AS Currency,
                   CASE source WHEN 0 THEN 'AutoSplit' WHEN 1 THEN 'InvoicePayment' ELSE 'CreditTopUp' END AS Source,
                   amount AS Amount, reference AS Reference, recorded_by AS RecordedBy, occurred_at_utc AS OccurredAtUtc
            FROM ticketing.fee_settlements
            WHERE organization_id = @OrganizationId
            ORDER BY occurred_at_utc DESC
            LIMIT 100
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        List<FeeAccountResponse> accounts = (await connection.QueryAsync<FeeAccountResponse>(
            new CommandDefinition(accountsSql, new { request.OrganizationId }, cancellationToken: cancellationToken))).AsList();

        List<FeeSettlementResponse> settlements = (await connection.QueryAsync<FeeSettlementResponse>(
            new CommandDefinition(settlementsSql, new { request.OrganizationId }, cancellationToken: cancellationToken))).AsList();

        return new OrganizationFeeAccountOverviewResponse(accounts, settlements);
    }
}

internal sealed class TopUpFeeCreditsCommandHandler(
    ISellerFeeAccountRepository repository,
    IOrganizationStatusStore statusStore,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<TopUpFeeCreditsCommand, FeeAccountResponse>
{
    public async Task<Result<FeeAccountResponse>> Handle(TopUpFeeCreditsCommand request, CancellationToken cancellationToken)
    {
        string currency = request.Currency.Trim().ToUpperInvariant();
        DateTime utcNow = dateTimeProvider.UtcNow;

        SellerFeeAccount? account = await repository.GetAsync(request.OrganizationId, currency, cancellationToken);
        if (account is null)
        {
            bool isVerified = await statusStore.IsVerifiedAsync(request.OrganizationId, cancellationToken);
            account = SellerFeeAccount.Create(
                request.OrganizationId,
                currency,
                isVerified ? FeeBillingMode.MonthlyInvoice : FeeBillingMode.PrepaidCredits,
                utcNow);
            repository.Insert(account);
        }

        Result topUp = account.TopUpCredits(request.Amount, utcNow);
        if (topUp.IsFailure)
        {
            return Result.Failure<FeeAccountResponse>(topUp.Error);
        }

        repository.InsertSettlement(FeeSettlement.Create(
            request.OrganizationId,
            currency,
            FeeSettlementSource.CreditTopUp,
            request.Amount,
            request.Reference,
            request.ActorId,
            utcNow));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ToResponse(account);
    }

    internal static FeeAccountResponse ToResponse(SellerFeeAccount account) =>
        new(
            account.Id,
            account.OrganizationId,
            account.Currency,
            account.BillingMode.ToString(),
            account.CreditBalance,
            account.UnpaidFeeBalance,
            account.GracePeriodEndsAtUtc,
            account.BillingBlocked,
            account.UpdatedAtUtc);
}

internal sealed class RecordFeeSettlementCommandHandler(
    ISellerFeeAccountRepository repository,
    IOrganizationStatusStore statusStore,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RecordFeeSettlementCommand, FeeAccountResponse>
{
    public async Task<Result<FeeAccountResponse>> Handle(RecordFeeSettlementCommand request, CancellationToken cancellationToken)
    {
        string currency = request.Currency.Trim().ToUpperInvariant();
        DateTime utcNow = dateTimeProvider.UtcNow;

        SellerFeeAccount? account = await repository.GetAsync(request.OrganizationId, currency, cancellationToken);
        if (account is null)
        {
            bool isVerified = await statusStore.IsVerifiedAsync(request.OrganizationId, cancellationToken);
            account = SellerFeeAccount.Create(
                request.OrganizationId,
                currency,
                isVerified ? FeeBillingMode.MonthlyInvoice : FeeBillingMode.PrepaidCredits,
                utcNow);
            repository.Insert(account);
        }

        Result settled = account.RecordSettlement(request.Amount, utcNow);
        if (settled.IsFailure)
        {
            return Result.Failure<FeeAccountResponse>(settled.Error);
        }

        repository.InsertSettlement(FeeSettlement.Create(
            request.OrganizationId,
            currency,
            FeeSettlementSource.InvoicePayment,
            request.Amount,
            request.Reference,
            request.ActorId,
            utcNow));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return TopUpFeeCreditsCommandHandler.ToResponse(account);
    }
}

internal sealed class GetPlatformFeeAccountsQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetPlatformFeeAccountsQuery, IReadOnlyList<PlatformFeeAccountSummaryResponse>>
{
    public async Task<Result<IReadOnlyList<PlatformFeeAccountSummaryResponse>>> Handle(
        GetPlatformFeeAccountsQuery request,
        CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT a.organization_id AS OrganizationId, s.organization_name AS OrganizationName, a.currency AS Currency,
                   CASE a.billing_mode WHEN 0 THEN 'MonthlyInvoice' ELSE 'PrepaidCredits' END AS BillingMode,
                   a.credit_balance AS CreditBalance, a.unpaid_fee_balance AS UnpaidFeeBalance,
                   a.grace_period_ends_at_utc AS GracePeriodEndsAtUtc, a.billing_blocked AS BillingBlocked,
                   a.updated_at_utc AS UpdatedAtUtc
            FROM ticketing.seller_fee_accounts a
            LEFT JOIN ticketing.sellers s ON s.organization_id = a.organization_id
            WHERE (@OnlyOverdue = FALSE OR a.unpaid_fee_balance > 0 OR a.billing_blocked)
            ORDER BY a.billing_blocked DESC, a.unpaid_fee_balance DESC, a.updated_at_utc DESC
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        List<PlatformFeeAccountSummaryResponse> rows = (await connection.QueryAsync<PlatformFeeAccountSummaryResponse>(
            new CommandDefinition(sql, new { request.OnlyOverdue }, cancellationToken: cancellationToken))).AsList();

        return rows;
    }
}
