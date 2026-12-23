using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;

namespace Evently.Modules.Ticketing.Application.Revenue.GetRevenueSummary;

/// <summary>An organization's revenue for a calendar year: totals, fee plan status, per event and per day.</summary>
public sealed record GetRevenueSummaryQuery(Guid ActorId, Guid OrganizationId, int Year)
    : IQuery<RevenueSummaryResponse>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ViewSales;
}

/// <param name="FeePlan">The plan in the seller's own currency; every currency with sales carries its own.</param>
public sealed record RevenueSummaryResponse(
    int Year,
    IReadOnlyList<CurrencyRevenueResponse> Currencies,
    FeePlanResponse FeePlan);

public sealed record FeePlanResponse(
    string Currency,
    decimal FreeRevenueThresholdPerYear,
    decimal Rate,
    decimal FixedPerPaidTicket,
    decimal CapRate);

public sealed record CurrencyRevenueResponse(
    string Currency,
    decimal Gross,
    decimal Fees,
    decimal Net,
    decimal Refunded,
    decimal TicketsSold,
    decimal FreeAllowanceRemaining,
    FeePlanResponse FeePlan,
    IReadOnlyList<EventRevenueResponse> Events,
    IReadOnlyList<DailyRevenueResponse> Days);

public sealed record EventRevenueResponse(Guid EventId, string Title, decimal Gross, decimal Fees, decimal Net, decimal TicketsSold);

public sealed record DailyRevenueResponse(DateOnly Date, decimal Gross, decimal Net, decimal TicketsSold);
