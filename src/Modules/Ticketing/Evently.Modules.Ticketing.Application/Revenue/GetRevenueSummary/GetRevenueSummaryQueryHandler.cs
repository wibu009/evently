using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Money;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Domain.Revenue;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Application.Revenue.GetRevenueSummary;

internal sealed class GetRevenueSummaryQueryHandler(
    IDbConnectionFactory dbConnectionFactory,
    ISellerStore sellerStore,
    IOptions<PlatformFeeOptions> feeOptions)
    : IQueryHandler<GetRevenueSummaryQuery, RevenueSummaryResponse>
{
    public async Task<Result<RevenueSummaryResponse>> Handle(GetRevenueSummaryQuery request, CancellationToken cancellationToken)
    {
        var from = new DateTime(request.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var parameters = new { request.OrganizationId, From = from, To = from.AddYears(1) };

        const string totalsSql =
            """
            SELECT currency AS Currency,
                   SUM(gross) AS Gross, SUM(fee) AS Fees, SUM(net) AS Net,
                   -SUM(CASE WHEN kind = 1 THEN gross ELSE 0 END) AS Refunded,
                   SUM(quantity) AS TicketsSold
            FROM ticketing.revenue_ledger
            WHERE organization_id = @OrganizationId AND occurred_at_utc >= @From AND occurred_at_utc < @To
            GROUP BY currency
            ORDER BY SUM(gross) DESC
            """;
        const string eventsSql =
            """
            SELECT l.currency AS Currency, l.event_id AS EventId, COALESCE(e.title, 'Unknown event') AS Title,
                   SUM(l.gross) AS Gross, SUM(l.fee) AS Fees, SUM(l.net) AS Net, SUM(l.quantity) AS TicketsSold
            FROM ticketing.revenue_ledger l
            LEFT JOIN ticketing.events e ON e.id = l.event_id
            WHERE l.organization_id = @OrganizationId AND l.occurred_at_utc >= @From AND l.occurred_at_utc < @To
            GROUP BY l.currency, l.event_id, e.title
            ORDER BY SUM(l.gross) DESC
            """;
        const string daysSql =
            """
            SELECT currency AS Currency, (occurred_at_utc AT TIME ZONE 'UTC')::date AS Date,
                   SUM(gross) AS Gross, SUM(net) AS Net, SUM(quantity) AS TicketsSold
            FROM ticketing.revenue_ledger
            WHERE organization_id = @OrganizationId AND occurred_at_utc >= @From AND occurred_at_utc < @To
            GROUP BY currency, (occurred_at_utc AT TIME ZONE 'UTC')::date
            ORDER BY 2
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        List<TotalsRow> totals = (await connection.QueryAsync<TotalsRow>(new CommandDefinition(totalsSql, parameters, cancellationToken: cancellationToken))).AsList();
        List<EventRow> events = (await connection.QueryAsync<EventRow>(new CommandDefinition(eventsSql, parameters, cancellationToken: cancellationToken))).AsList();
        List<DayRow> days = (await connection.QueryAsync<DayRow>(new CommandDefinition(daysSql, parameters, cancellationToken: cancellationToken))).AsList();

        SellerSnapshot? seller = await sellerStore.GetAsync(request.OrganizationId, cancellationToken);

        return new RevenueSummaryResponse(
            request.Year,
            [.. totals.Select(t => new CurrencyRevenueResponse(
                t.Currency,
                t.Gross,
                t.Fees,
                t.Net,
                t.Refunded,
                t.TicketsSold,
                decimal.Max(decimal.Zero, PlanFor(t.Currency).FreeRevenueThresholdPerYear - t.Gross),
                PlanFor(t.Currency),
                [.. events.Where(e => e.Currency == t.Currency).Select(e => new EventRevenueResponse(e.EventId, e.Title, e.Gross, e.Fees, e.Net, e.TicketsSold))],
                [.. days.Where(d => d.Currency == t.Currency).Select(d => new DailyRevenueResponse(d.Date, d.Gross, d.Net, d.TicketsSold))]))],
            PlanFor(Currencies.ForCountry(seller?.CountryCode)));
    }

    private FeePlanResponse PlanFor(string currency)
    {
        PlatformFeePolicy plan = feeOptions.Value.For(currency);

        return new FeePlanResponse(plan.Currency, plan.FreeRevenueThresholdPerYear, plan.Rate, plan.FixedPerPaidTicket, plan.CapRate);
    }

    private sealed record TotalsRow(string Currency, decimal Gross, decimal Fees, decimal Net, decimal Refunded, decimal TicketsSold);

    private sealed record EventRow(string Currency, Guid EventId, string Title, decimal Gross, decimal Fees, decimal Net, decimal TicketsSold);

    private sealed record DayRow(string Currency, DateOnly Date, decimal Gross, decimal Net, decimal TicketsSold);
}
