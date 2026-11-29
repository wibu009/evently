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
    [
        "occurred_at_utc", "occurred_at_local", "time_zone", "kind", "receipt_number", "order_id", "event", "ticket_type",
        "quantity", "gross", "evently_fee", "net", "currency"
    ];

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("organizations/{id:guid}/ledger.csv", async (Guid id, int? year, int? month, ICurrentActor actor, ISender sender, HttpContext http) =>
            {
                Result<LedgerExport> result = await sender.Send(new GetLedgerLinesQuery(actor.Id, id, year ?? DateTime.UtcNow.Year, month));
                if (result.IsFailure)
                {
                    return ApiResults.Problem(result);
                }

                LedgerExport export = result.Value;
                http.Response.Headers.ContentDisposition = $"attachment; filename=\"evently-ledger-{export.PeriodLabel}.csv\"";

                // Streamed row by row: a busy seller's year is exported whole, never cut at an arbitrary limit.
                return Results.Stream(
                    body => Csv.StreamAsync(
                        body,
                        Headers,
                        Rows(export),
                        http.RequestAborted),
                    "text/csv; charset=utf-8");
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags("Revenue")
            .WithName("Export Ledger")
            .WithSummary("Every sale and refund line of a year or month (seller's time zone) as streamed CSV");
    }

    private static async IAsyncEnumerable<IReadOnlyList<object?>> Rows(LedgerExport export)
    {
        await foreach (LedgerLineResponse l in export.Lines)
        {
            yield return
            [
                l.OccurredAtUtc, l.OccurredAtLocal.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture), export.TimeZone,
                l.Kind, l.ReceiptNumber, l.OrderId, l.EventTitle, l.TicketType, l.Quantity, l.Gross, l.Fee, l.Net, l.Currency
            ];
        }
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
