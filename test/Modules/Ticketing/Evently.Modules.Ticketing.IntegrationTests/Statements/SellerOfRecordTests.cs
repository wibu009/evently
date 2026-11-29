using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Carts;
using Evently.Modules.Ticketing.Application.Carts.AddItemToCart;
using Evently.Modules.Ticketing.Application.Orders.CreateOrder;
using Evently.Modules.Ticketing.Application.Revenue.RecordSale;
using Evently.Modules.Ticketing.Application.Statements;
using Evently.Modules.Ticketing.IntegrationTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Ticketing.IntegrationTests.Statements;

public class SellerOfRecordTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task PaidTickets_AreRefused_UntilTheSellerIsReady()
    {
        var organizationId = Guid.CreateVersion7();
        var tier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), tier, 10m, organizationId, price: 20m);
        await Sender.SetSellerAsync(organizationId, canSellPaidTickets: false);
        Guid fan = await Sender.CreateCustomerAsync(Guid.CreateVersion7());

        Result refused = await Sender.Send(new AddItemToCartCommand(fan, tier, 1m));
        await Sender.SetSellerAsync(organizationId, canSellPaidTickets: true);
        Result accepted = await Sender.Send(new AddItemToCartCommand(fan, tier, 1m));

        refused.Error.Should().Be(CartErrors.SellerNotReady);
        accepted.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Receipt_IsIssuedInTheSellersName_AndOnlyToTheBuyer()
    {
        var organizationId = Guid.CreateVersion7();
        var tier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), tier, 10m, organizationId, price: 15m, startsAtUtc: DateTime.UtcNow.AddDays(5));
        Guid fan = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        Guid stranger = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        await Sender.Send(new AddItemToCartCommand(fan, tier, 2m));
        Guid orderId = (await Sender.Send(new CreateOrderCommand(fan))).Value;
        await Sender.PayOrderAsync(PaymentSimulator, orderId, fan);

        OrderReceiptResponse receipt = (await Sender.Send(new GetOrderReceiptQuery(orderId, fan))).Value;
        Result<OrderReceiptResponse> foreign = await Sender.Send(new GetOrderReceiptQuery(orderId, stranger));

        receipt.Seller!.LegalName.Should().Be("Test Promotions GmbH");
        receipt.Seller.TaxId.Should().Be("DE123456789");
        receipt.Marketplace.CountryCode.Should().Be("VN");
        receipt.Lines.Should().ContainSingle().Which.Quantity.Should().Be(2m);
        receipt.Total.Should().Be(30m);
        receipt.PaidAtUtc.Should().NotBeNull();
        receipt.ReceiptNumber.Should().StartWith($"EV-{DateTime.UtcNow:yyyy}-");
        foreign.IsFailure.Should().BeTrue();
    }

    [Fact]
    public async Task Statement_AndLedger_AddUpToTheSales()
    {
        var organizationId = Guid.CreateVersion7();
        var tier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), tier, 10m, organizationId, price: 40m, startsAtUtc: DateTime.UtcNow.AddDays(5));
        Guid fan = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        await Sender.Send(new AddItemToCartCommand(fan, tier, 3m));
        Guid orderId = (await Sender.Send(new CreateOrderCommand(fan))).Value;
        await Sender.PayOrderAsync(PaymentSimulator, orderId, fan);

        // The outbox books the sale too; the command is idempotent, so calling it here just removes the race.
        (await Sender.Send(new RecordSaleCommand(orderId))).IsSuccess.Should().BeTrue();

        SellerStatementResponse statement = (await Sender.Send(new GetSellerStatementQuery(CommandHelpers.ActorId, organizationId, DateTime.UtcNow.Year))).Value;

        StatementTotals totals = statement.Currencies.Single().Totals;
        totals.Sales.Should().Be(120m);
        totals.Gross.Should().Be(120m);
        totals.Net.Should().Be(totals.Gross - totals.Fees);
        statement.Seller!.LegalName.Should().Be("Test Promotions GmbH");

        IReadOnlyList<LedgerLineResponse> lines = (await Sender.Send(new GetLedgerLinesQuery(
            CommandHelpers.ActorId, organizationId, new DateTime(DateTime.UtcNow.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc), DateTime.UtcNow.AddDays(1)))).Value;
        lines.Sum(l => l.Gross).Should().Be(120m);
        lines.Should().OnlyContain(l => l.Kind == "Sale");
    }
}
