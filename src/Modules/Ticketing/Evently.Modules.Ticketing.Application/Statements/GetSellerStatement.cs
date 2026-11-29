using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Application.Statements;

/// <summary>
/// A seller's annual statement from the append-only revenue ledger: per month and currency, what fans paid, what was
/// refunded, Evently's fee and what the seller keeps. Refund lines are negative, so every column already nets out.
/// </summary>
public sealed record GetSellerStatementQuery(Guid ActorId, Guid OrganizationId, int Year)
    : IQuery<SellerStatementResponse>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ViewSales;
}

public sealed record SellerStatementResponse(
    int Year,
    PartyResponse? Seller,
    PartyResponse Marketplace,
    IReadOnlyList<StatementCurrency> Currencies,
    DateTime GeneratedAtUtc);

public sealed record StatementCurrency(string Currency, IReadOnlyList<StatementMonth> Months, StatementTotals Totals);

public sealed record StatementMonth(int Month, decimal Tickets, decimal Sales, decimal Refunds, decimal Gross, decimal Fees, decimal Net, int Orders);

public sealed record StatementTotals(decimal Tickets, decimal Sales, decimal Refunds, decimal Gross, decimal Fees, decimal Net, int Orders);

internal sealed class GetSellerStatementQueryHandler(IDbConnectionFactory dbConnectionFactory, IOptions<PlatformEntityOptions> platform)
    : IQueryHandler<GetSellerStatementQuery, SellerStatementResponse>
{
    public async Task<Result<SellerStatementResponse>> Handle(GetSellerStatementQuery request, CancellationToken cancellationToken)
    {
        var from = new DateTime(request.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // kind 0 = sale (positive), 1 = refund (negative amounts).
        const string sql =
            """
            SELECT currency AS Currency, EXTRACT(MONTH FROM occurred_at_utc)::int AS Month,
                   SUM(quantity) AS Tickets,
                   COALESCE(SUM(gross) FILTER (WHERE kind = 0), 0) AS Sales,
                   COALESCE(-SUM(gross) FILTER (WHERE kind = 1), 0) AS Refunds,
                   SUM(gross) AS Gross, SUM(fee) AS Fees, SUM(net) AS Net,
                   COUNT(DISTINCT order_id) FILTER (WHERE kind = 0)::int AS Orders
            FROM ticketing.revenue_ledger
            WHERE organization_id = @OrganizationId AND occurred_at_utc >= @From AND occurred_at_utc < @To
            GROUP BY currency, EXTRACT(MONTH FROM occurred_at_utc)
            ORDER BY currency, Month
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        List<MonthRow> rows = (await connection.QueryAsync<MonthRow>(new CommandDefinition(
            sql,
            new { request.OrganizationId, From = from, To = from.AddYears(1) },
            cancellationToken: cancellationToken))).AsList();

        SellerRow? seller = await connection.QuerySingleOrDefaultAsync<SellerRow>(new CommandDefinition(
            $"SELECT {SellerRow.Columns} FROM ticketing.sellers s WHERE s.organization_id = @OrganizationId",
            new { request.OrganizationId },
            cancellationToken: cancellationToken));

        var currencies = rows
            .GroupBy(r => r.Currency, StringComparer.Ordinal)
            .Select(g =>
            {
                var months = g
                    .Select(r => new StatementMonth(r.Month, r.Tickets, r.Sales, r.Refunds, r.Gross, r.Fees, r.Net, r.Orders))
                    .ToList();

                return new StatementCurrency(
                    g.Key,
                    months,
                    new StatementTotals(
                        months.Sum(m => m.Tickets),
                        months.Sum(m => m.Sales),
                        months.Sum(m => m.Refunds),
                        months.Sum(m => m.Gross),
                        months.Sum(m => m.Fees),
                        months.Sum(m => m.Net),
                        months.Sum(m => m.Orders)));
            })
            .ToList();

        return new SellerStatementResponse(request.Year, seller?.ToParty(), platform.Value.ToParty(), currencies, DateTime.UtcNow);
    }

    private sealed record MonthRow(string Currency, int Month, decimal Tickets, decimal Sales, decimal Refunds, decimal Gross, decimal Fees, decimal Net, int Orders);
}

/// <summary>Every ledger line of an organization in a period — the source document behind the statement (CSV export).</summary>
public sealed record GetLedgerLinesQuery(Guid ActorId, Guid OrganizationId, DateTime FromUtc, DateTime ToUtc)
    : IQuery<IReadOnlyList<LedgerLineResponse>>, IOrganizationScoped
{
    public const int MaxLines = 50_000;

    public OrganizationCapability RequiredCapability => OrganizationCapability.ViewSales;
}

public sealed record LedgerLineResponse(
    DateTime OccurredAtUtc,
    string Kind,
    string ReceiptNumber,
    Guid OrderId,
    string EventTitle,
    string TicketType,
    decimal Quantity,
    decimal Gross,
    decimal Fee,
    decimal Net,
    string Currency);

internal sealed class GetLedgerLinesQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetLedgerLinesQuery, IReadOnlyList<LedgerLineResponse>>
{
    public async Task<Result<IReadOnlyList<LedgerLineResponse>>> Handle(GetLedgerLinesQuery request, CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT r.occurred_at_utc AS OccurredAtUtc, r.kind AS Kind, r.order_id AS OrderId, o.created_at_utc AS OrderedAtUtc,
                   COALESCE(e.title, '') AS EventTitle, COALESCE(tt.name, '') AS TicketType,
                   r.quantity AS Quantity, r.gross AS Gross, r.fee AS Fee, r.net AS Net, r.currency AS Currency
            FROM ticketing.revenue_ledger r
            JOIN ticketing.orders o ON o.id = r.order_id
            LEFT JOIN ticketing.ticket_types tt ON tt.id = r.ticket_type_id
            LEFT JOIN ticketing.events e ON e.id = r.event_id
            WHERE r.organization_id = @OrganizationId AND r.occurred_at_utc >= @FromUtc AND r.occurred_at_utc < @ToUtc
            ORDER BY r.occurred_at_utc, r.id
            LIMIT @Max
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        IEnumerable<LineRow> rows = await connection.QueryAsync<LineRow>(new CommandDefinition(
            sql,
            new { request.OrganizationId, request.FromUtc, request.ToUtc, Max = GetLedgerLinesQuery.MaxLines },
            cancellationToken: cancellationToken));

        return rows
            .Select(r => new LedgerLineResponse(
                r.OccurredAtUtc,
                r.Kind == 0 ? "Sale" : "Refund",
                GetOrderReceiptQueryHandler.ReceiptNumber(r.OrderedAtUtc, r.OrderId),
                r.OrderId,
                r.EventTitle,
                r.TicketType,
                r.Quantity,
                r.Gross,
                r.Fee,
                r.Net,
                r.Currency))
            .ToList();
    }

    private sealed record LineRow(
        DateTime OccurredAtUtc,
        int Kind,
        Guid OrderId,
        DateTime OrderedAtUtc,
        string EventTitle,
        string TicketType,
        decimal Quantity,
        decimal Gross,
        decimal Fee,
        decimal Net,
        string Currency);
}

/// <summary>
/// Evently's fee statement for one month: per seller and currency, the fees Evently earned (net of fee refunds),
/// with the seller's legal details — the basis for Evently's own invoices (e-invoices) for its platform fee.
/// </summary>
public sealed record GetPlatformFeeStatementQuery(int Year, int Month) : IQuery<PlatformFeeStatementResponse>;

public sealed record PlatformFeeStatementResponse(int Year, int Month, PartyResponse Issuer, IReadOnlyList<FeeStatementLine> Lines);

public sealed record FeeStatementLine(
    Guid OrganizationId,
    PartyResponse? Seller,
    string Currency,
    decimal Tickets,
    decimal Gross,
    decimal Fees,
    decimal FeeRefunds,
    decimal NetFees,
    int Orders);

internal sealed class GetPlatformFeeStatementQueryHandler(IDbConnectionFactory dbConnectionFactory, IOptions<PlatformEntityOptions> platform)
    : IQueryHandler<GetPlatformFeeStatementQuery, PlatformFeeStatementResponse>
{
    public async Task<Result<PlatformFeeStatementResponse>> Handle(GetPlatformFeeStatementQuery request, CancellationToken cancellationToken)
    {
        if (request.Month is < 1 or > 12 || request.Year is < 2000 or > 2100)
        {
            return Result.Failure<PlatformFeeStatementResponse>(Error.Problem("Statements.InvalidPeriod", "Choose a valid month"));
        }

        var from = new DateTime(request.Year, request.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        string sql =
            $"""
            SELECT r.organization_id AS OrganizationId, r.currency AS Currency, SUM(r.quantity) AS Tickets, SUM(r.gross) AS Gross,
                   COALESCE(SUM(r.fee) FILTER (WHERE r.kind = 0), 0) AS Fees,
                   COALESCE(-SUM(r.fee) FILTER (WHERE r.kind = 1), 0) AS FeeRefunds,
                   SUM(r.fee) AS NetFees,
                   COUNT(DISTINCT r.order_id) FILTER (WHERE r.kind = 0)::int AS Orders,
                   s.organization_id IS NOT NULL AS HasSeller,
                   {SellerRow.Columns}
            FROM ticketing.revenue_ledger r
            LEFT JOIN ticketing.sellers s ON s.organization_id = r.organization_id
            WHERE r.occurred_at_utc >= @From AND r.occurred_at_utc < @To
            GROUP BY r.organization_id, r.currency, s.organization_id
            ORDER BY SUM(r.fee) DESC
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        IEnumerable<FeeRow> rows = await connection.QueryAsync<FeeRow>(
            new CommandDefinition(sql, new { From = from, To = from.AddMonths(1) }, cancellationToken: cancellationToken));

        return new PlatformFeeStatementResponse(
            request.Year,
            request.Month,
            platform.Value.ToParty(),
            rows.Select(r => new FeeStatementLine(
                    r.OrganizationId,
                    r.HasSeller
                        ? new SellerRow(r.OrganizationName!, r.EntityType ?? 0, r.LegalName!, r.CountryCode!, r.TaxId, r.Address!, r.BillingEmail!, r.VatRegistered ?? false).ToParty()
                        : null,
                    r.Currency,
                    r.Tickets,
                    r.Gross,
                    r.Fees,
                    r.FeeRefunds,
                    r.NetFees,
                    r.Orders))
                .ToList());
    }

    private sealed record FeeRow(
        Guid OrganizationId,
        string Currency,
        decimal Tickets,
        decimal Gross,
        decimal Fees,
        decimal FeeRefunds,
        decimal NetFees,
        int Orders,
        bool HasSeller,
        string? OrganizationName,
        int? EntityType,
        string? LegalName,
        string? CountryCode,
        string? TaxId,
        string? Address,
        string? BillingEmail,
        bool? VatRegistered);
}
