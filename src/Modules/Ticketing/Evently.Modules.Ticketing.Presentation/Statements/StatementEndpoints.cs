using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Ticketing.Application.Statements;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Ticketing.Presentation.Statements;

internal sealed class GetOrderReceiptEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("orders/{id:guid}/receipt", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result<OrderReceiptResponse> result = await sender.Send(new GetOrderReceiptQuery(id, actor.Id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(Permissions.GetOrders)
            .RequireAuthorization(AppPolicies.Customer)
            .WithTags(Tags.Orders)
            .WithName("Get Order Receipt")
            .WithSummary("The fan's receipt, issued in the seller of record's name");
    }
}

internal sealed class GetSellerStatementEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("organizations/{id:guid}/statements", async (Guid id, int? year, ICurrentActor actor, ISender sender) =>
            {
                Result<SellerStatementResponse> result = await sender.Send(new GetSellerStatementQuery(actor.Id, id, year ?? DateTime.UtcNow.Year));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags("Revenue")
            .WithName("Get Seller Statement")
            .WithSummary("Annual statement per month and currency: sales, refunds, Evently fee and net");
    }
}

internal sealed class ExportLedgerEndpoint : IEndpoint
{
    private static readonly string[] Headers =
        ["occurred_at_utc", "kind", "receipt_number", "order_id", "event", "ticket_type", "quantity", "gross", "evently_fee", "net", "currency"];

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("organizations/{id:guid}/ledger.csv", async (Guid id, int? year, int? month, ICurrentActor actor, ISender sender) =>
            {
                (DateTime from, DateTime to) = StatementPeriod.Of(year, month);
                Result<IReadOnlyList<LedgerLineResponse>> result = await sender.Send(new GetLedgerLinesQuery(actor.Id, id, from, to));
                if (result.IsFailure)
                {
                    return ApiResults.Problem(result);
                }

                byte[] csv = Csv.Write(
                    Headers,
                    result.Value.Select(l => (IReadOnlyList<object?>)
                        [l.OccurredAtUtc, l.Kind, l.ReceiptNumber, l.OrderId, l.EventTitle, l.TicketType, l.Quantity, l.Gross, l.Fee, l.Net, l.Currency]));

                return Results.File(csv, "text/csv; charset=utf-8", $"evently-ledger-{StatementPeriod.Label(year, month)}.csv");
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags("Revenue")
            .WithName("Export Ledger")
            .WithSummary("Every sale and refund line of a year or month as CSV (for the seller's accountant)");
    }
}

internal sealed class GetPlatformFeeStatementEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("console/fee-statements", async (int? year, int? month, ISender sender) =>
            {
                DateTime now = DateTime.UtcNow;
                Result<PlatformFeeStatementResponse> result = await sender.Send(new GetPlatformFeeStatementQuery(year ?? now.Year, month ?? now.Month));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .WithTags("Console")
            .WithName("Get Platform Fee Statement")
            .WithSummary("Evently's fees per seller for one month, with each seller's legal details");
    }
}

internal sealed class ExportPlatformFeeStatementEndpoint : IEndpoint
{
    private static readonly string[] Headers =
    [
        "organization_id", "trading_name", "seller_legal_name", "seller_type", "seller_country", "seller_tax_id",
        "seller_address", "seller_billing_email", "seller_vat_registered", "currency", "orders", "tickets", "gross_sales",
        "fees", "fee_refunds", "net_fees"
    ];

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("console/fee-statements.csv", async (int? year, int? month, ISender sender) =>
            {
                DateTime now = DateTime.UtcNow;
                int y = year ?? now.Year;
                int m = month ?? now.Month;
                Result<PlatformFeeStatementResponse> result = await sender.Send(new GetPlatformFeeStatementQuery(y, m));
                if (result.IsFailure)
                {
                    return ApiResults.Problem(result);
                }

                byte[] csv = Csv.Write(
                    Headers,
                    result.Value.Lines.Select(l => (IReadOnlyList<object?>)
                    [
                        l.OrganizationId, l.Seller?.TradingName, l.Seller?.LegalName, l.Seller?.EntityType, l.Seller?.CountryCode,
                        l.Seller?.TaxId, l.Seller?.Address, l.Seller?.Email, l.Seller?.VatRegistered, l.Currency, l.Orders, l.Tickets,
                        l.Gross, l.Fees, l.FeeRefunds, l.NetFees
                    ]));

                return Results.File(csv, "text/csv; charset=utf-8", $"evently-fees-{y}-{m:00}.csv");
            })
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .WithTags("Console")
            .WithName("Export Platform Fee Statement")
            .WithSummary("The monthly fee statement as CSV (basis for Evently's fee invoices)");
    }
}

internal static class StatementPeriod
{
    /// <summary>A calendar month, or the whole year when no month is given (UTC).</summary>
    public static (DateTime From, DateTime To) Of(int? year, int? month)
    {
        int y = year is >= 2000 and <= 2100 ? year.Value : DateTime.UtcNow.Year;
        if (month is >= 1 and <= 12)
        {
            var start = new DateTime(y, month.Value, 1, 0, 0, 0, DateTimeKind.Utc);
            return (start, start.AddMonths(1));
        }

        var yearStart = new DateTime(y, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        return (yearStart, yearStart.AddYears(1));
    }

    public static string Label(int? year, int? month)
    {
        (DateTime from, _) = Of(year, month);
        return month is >= 1 and <= 12 ? $"{from:yyyy-MM}" : $"{from:yyyy}";
    }
}
