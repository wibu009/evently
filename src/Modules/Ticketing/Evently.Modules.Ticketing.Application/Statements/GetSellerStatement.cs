using System.Data.Common;
using System.Runtime.CompilerServices;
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
/// refunded, Evently's fee and what the seller keeps. Months are calendar months in the seller's own time zone; the
/// seller block is the identity frozen on the period's latest order. Refund lines are negative, so columns net out.
/// </summary>
public sealed record GetSellerStatementQuery(Guid ActorId, Guid OrganizationId, int Year)
    : IQuery<SellerStatementResponse>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ViewSales;
}

public sealed record SellerStatementResponse(
    int Year,
    string TimeZone,
    PartyResponse? Seller,
    PartyResponse Marketplace,
    IReadOnlyList<StatementCurrency> Currencies,
    DateTime GeneratedAtUtc);

public sealed record StatementCurrency(string Currency, IReadOnlyList<StatementMonth> Months, StatementTotals Totals);

public sealed record StatementMonth(int Month, decimal Tickets, decimal Sales, decimal Refunds, decimal Gross, decimal Fees, decimal Net, int Orders);

public sealed record StatementTotals(decimal Tickets, decimal Sales, decimal Refunds, decimal Gross, decimal Fees, decimal Net, int Orders);

internal static class StatementSql
{
    /// <summary>The seller's time zone and current identity (fallback for periods without a frozen snapshot).</summary>
    internal static async Task<SellerRow?> CurrentSellerAsync(DbConnection connection, Guid organizationId, CancellationToken cancellationToken) =>
        await connection.QuerySingleOrDefaultAsync<SellerRow>(new CommandDefinition(
            $"SELECT {SellerRow.Columns} FROM ticketing.sellers s WHERE s.organization_id = @OrganizationId",
            new { OrganizationId = organizationId },
            cancellationToken: cancellationToken));
}

internal sealed class GetSellerStatementQueryHandler(IDbConnectionFactory dbConnectionFactory, IOptions<PlatformEntityOptions> platform)
    : IQueryHandler<GetSellerStatementQuery, SellerStatementResponse>
{
    public async Task<Result<SellerStatementResponse>> Handle(GetSellerStatementQuery request, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        SellerRow? current = await StatementSql.CurrentSellerAsync(connection, request.OrganizationId, cancellationToken);
        TimeZoneInfo zone = StatementPeriod.Zone(current?.TimeZone);
        (DateTime from, DateTime to) = StatementPeriod.Of(request.Year, null, zone);

        // kind 0 = sale (positive), 1 = refund (negative amounts). Months are local to the seller.
        const string sql =
            """
            SELECT currency AS Currency, EXTRACT(MONTH FROM occurred_at_utc AT TIME ZONE @Tz)::int AS Month,
                   SUM(quantity) AS Tickets,
                   COALESCE(SUM(gross) FILTER (WHERE kind = 0), 0) AS Sales,
                   COALESCE(-SUM(gross) FILTER (WHERE kind = 1), 0) AS Refunds,
                   SUM(gross) AS Gross, SUM(fee) AS Fees, SUM(net) AS Net,
                   COUNT(DISTINCT order_id) FILTER (WHERE kind = 0)::int AS Orders
            FROM ticketing.revenue_ledger
            WHERE organization_id = @OrganizationId AND occurred_at_utc >= @From AND occurred_at_utc < @To
            GROUP BY currency, 2
            ORDER BY currency, 2
            """;

        List<MonthRow> rows = (await connection.QueryAsync<MonthRow>(new CommandDefinition(
            sql,
            new { request.OrganizationId, From = from, To = to, Tz = StatementPeriod.SqlName(zone) },
            cancellationToken: cancellationToken))).AsList();

        const string snapshotSql =
            """
            SELECT seller_snapshot::text FROM ticketing.orders
            WHERE organization_id = @OrganizationId AND created_at_utc >= @From AND created_at_utc < @To AND seller_snapshot IS NOT NULL
            ORDER BY created_at_utc DESC
            LIMIT 1
            """;
        var frozen = DocumentParties.Parse(await connection.ExecuteScalarAsync<string?>(new CommandDefinition(
            snapshotSql,
            new { request.OrganizationId, From = from, To = to },
            cancellationToken: cancellationToken)));

        var currencies = rows
            .GroupBy(r => r.Currency, StringComparer.Ordinal)
            .Select(g =>
            {
                var months = g.Select(r => new StatementMonth(r.Month, r.Tickets, r.Sales, r.Refunds, r.Gross, r.Fees, r.Net, r.Orders)).ToList();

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

        return new SellerStatementResponse(
            request.Year,
            StatementPeriod.SqlName(zone),
            frozen?.Seller ?? current?.ToParty(),
            frozen?.Marketplace ?? platform.Value.ToParty(),
            currencies,
            DateTime.UtcNow);
    }

    private sealed record MonthRow(string Currency, int Month, decimal Tickets, decimal Sales, decimal Refunds, decimal Gross, decimal Fees, decimal Net, int Orders);
}

/// <summary>
/// Every ledger line of an organization in a year (or one month) of the seller's own calendar — the source document
/// behind the statement. Streamed straight from the database, so there is no size cap and nothing is silently cut.
/// </summary>
public sealed record GetLedgerLinesQuery(Guid ActorId, Guid OrganizationId, int Year, int? Month = null)
    : IQuery<LedgerExport>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ViewSales;
}

public sealed record LedgerExport(string TimeZone, string PeriodLabel, IAsyncEnumerable<LedgerLineResponse> Lines);

public sealed record LedgerLineResponse(
    DateTime OccurredAtUtc,
    DateTime OccurredAtLocal,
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
    : IQueryHandler<GetLedgerLinesQuery, LedgerExport>
{
    public async Task<Result<LedgerExport>> Handle(GetLedgerLinesQuery request, CancellationToken cancellationToken)
    {
        TimeZoneInfo zone;
        await using (DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken))
        {
            SellerRow? seller = await StatementSql.CurrentSellerAsync(connection, request.OrganizationId, cancellationToken);
            zone = StatementPeriod.Zone(seller?.TimeZone);
        }

        (DateTime from, DateTime to) = StatementPeriod.Of(request.Year, request.Month, zone);
        string label = request.Month is >= 1 and <= 12 ? $"{request.Year}-{request.Month:00}" : $"{request.Year}";

        return new LedgerExport(StatementPeriod.SqlName(zone), label, StreamAsync(request.OrganizationId, from, to, zone, cancellationToken));
    }

    private async IAsyncEnumerable<LedgerLineResponse> StreamAsync(
        Guid organizationId,
        DateTime from,
        DateTime to,
        TimeZoneInfo zone,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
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
            WHERE r.organization_id = @OrganizationId AND r.occurred_at_utc >= @From AND r.occurred_at_utc < @To
            ORDER BY r.occurred_at_utc, r.id
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await foreach (LineRow r in connection.QueryUnbufferedAsync<LineRow>(sql, new { OrganizationId = organizationId, From = from, To = to })
                           .WithCancellation(cancellationToken))
        {
            yield return new LedgerLineResponse(
                r.OccurredAtUtc,
                TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(r.OccurredAtUtc, DateTimeKind.Utc), zone),
                r.Kind == 0 ? "Sale" : "Refund",
                GetOrderReceiptQueryHandler.ReceiptNumber(r.OrderedAtUtc, r.OrderId),
                r.OrderId,
                r.EventTitle,
                r.TicketType,
                r.Quantity,
                r.Gross,
                r.Fee,
                r.Net,
                r.Currency);
        }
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
/// Evently's fee statement for one month of Evently's own calendar (the platform's time zone): per seller and currency,
/// the fees Evently earned (net of fee refunds), with the seller identity frozen on the month's latest order — the basis
/// for Evently's own invoices (e-invoices) for its platform fee.
/// </summary>
public sealed record GetPlatformFeeStatementQuery(int Year, int Month) : IQuery<PlatformFeeStatementResponse>;

public sealed record PlatformFeeStatementResponse(int Year, int Month, string TimeZone, PartyResponse Issuer, IReadOnlyList<FeeStatementLine> Lines);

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

        TimeZoneInfo zone = StatementPeriod.Zone(platform.Value.TimeZone);
        (DateTime from, DateTime to) = StatementPeriod.Of(request.Year, request.Month, zone);

        string sql =
            $"""
            WITH fees AS (
                SELECT r.organization_id, r.currency, SUM(r.quantity) AS tickets, SUM(r.gross) AS gross,
                       COALESCE(SUM(r.fee) FILTER (WHERE r.kind = 0), 0) AS fees,
                       COALESCE(-SUM(r.fee) FILTER (WHERE r.kind = 1), 0) AS fee_refunds,
                       SUM(r.fee) AS net_fees,
                       COUNT(DISTINCT r.order_id) FILTER (WHERE r.kind = 0)::int AS orders
                FROM ticketing.revenue_ledger r
                WHERE r.occurred_at_utc >= @From AND r.occurred_at_utc < @To
                GROUP BY r.organization_id, r.currency),
            frozen AS (
                SELECT DISTINCT ON (o.organization_id) o.organization_id, o.seller_snapshot::text AS snapshot
                FROM ticketing.orders o
                WHERE o.created_at_utc >= @From AND o.created_at_utc < @To AND o.seller_snapshot IS NOT NULL
                ORDER BY o.organization_id, o.created_at_utc DESC)
            SELECT f.organization_id AS OrganizationId, f.currency AS Currency, f.tickets AS Tickets, f.gross AS Gross,
                   f.fees AS Fees, f.fee_refunds AS FeeRefunds, f.net_fees AS NetFees, f.orders AS Orders,
                   fr.snapshot AS Snapshot, s.organization_id IS NOT NULL AS HasSeller,
                   {SellerRow.Columns}
            FROM fees f
            LEFT JOIN frozen fr ON fr.organization_id = f.organization_id
            LEFT JOIN ticketing.sellers s ON s.organization_id = f.organization_id
            ORDER BY f.net_fees DESC
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        IEnumerable<FeeRow> rows = await connection.QueryAsync<FeeRow>(
            new CommandDefinition(sql, new { From = from, To = to }, cancellationToken: cancellationToken));

        return new PlatformFeeStatementResponse(
            request.Year,
            request.Month,
            StatementPeriod.SqlName(zone),
            platform.Value.ToParty(),
            rows.Select(r => new FeeStatementLine(
                    r.OrganizationId,
                    DocumentParties.Parse(r.Snapshot)?.Seller ?? (r.HasSeller
                        ? new SellerRow(r.OrganizationName!, r.EntityType ?? 0, r.LegalName!, r.CountryCode!, r.TaxId, r.Address!, r.BillingEmail!, r.VatRegistered ?? false, r.TimeZone ?? "UTC").ToParty()
                        : null),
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
        string? Snapshot,
        bool HasSeller,
        string? OrganizationName,
        int? EntityType,
        string? LegalName,
        string? CountryCode,
        string? TaxId,
        string? Address,
        string? BillingEmail,
        bool? VatRegistered,
        string? TimeZone);
}
