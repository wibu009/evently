using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;

namespace Evently.Modules.Ticketing.Application.Revenue.FeeAccounts;

public sealed record FeeAccountResponse(
    Guid Id,
    Guid OrganizationId,
    string Currency,
    string BillingMode,
    decimal CreditBalance,
    decimal UnpaidFeeBalance,
    DateTime? GracePeriodEndsAtUtc,
    bool BillingBlocked,
    DateTime UpdatedAtUtc);

public sealed record FeeSettlementResponse(
    Guid Id,
    Guid OrganizationId,
    string Currency,
    string Source,
    decimal Amount,
    string Reference,
    Guid RecordedBy,
    DateTime OccurredAtUtc);

public sealed record OrganizationFeeAccountOverviewResponse(
    IReadOnlyList<FeeAccountResponse> Accounts,
    IReadOnlyList<FeeSettlementResponse> Settlements);

public sealed record PlatformFeeAccountSummaryResponse(
    Guid OrganizationId,
    string? OrganizationName,
    string Currency,
    string BillingMode,
    decimal CreditBalance,
    decimal UnpaidFeeBalance,
    DateTime? GracePeriodEndsAtUtc,
    bool BillingBlocked,
    DateTime UpdatedAtUtc);

public sealed record GetOrganizationFeeAccountQuery(Guid ActorId, Guid OrganizationId)
    : IQuery<OrganizationFeeAccountOverviewResponse>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ViewSales;
}

/// <summary>
/// Evently staff record prepaid fee credits after the seller's payment to Evently has arrived.
/// Never organizer-callable: the seller would otherwise mint credits without paying.
/// </summary>
public sealed record TopUpFeeCreditsCommand(
    Guid ActorId,
    Guid OrganizationId,
    string Currency,
    decimal Amount,
    string Reference) : ICommand<FeeAccountResponse>;

public sealed record RecordFeeSettlementCommand(
    Guid ActorId,
    Guid OrganizationId,
    string Currency,
    decimal Amount,
    string Reference) : ICommand<FeeAccountResponse>;

public sealed record GetPlatformFeeAccountsQuery(bool OnlyOverdue = false)
    : IQuery<IReadOnlyList<PlatformFeeAccountSummaryResponse>>;
