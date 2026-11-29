using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Carts;
using Evently.Modules.Ticketing.Application.Carts.AddItemToCart;
using Evently.Modules.Ticketing.Application.Orders.CreateOrder;
using Evently.Modules.Ticketing.Application.Revenue.RecordSale;
using Evently.Modules.Ticketing.Application.Statements;
using Evently.Modules.Ticketing.IntegrationTests.Abstractions;
using Evently.Modules.Ticketing.Application.TicketTypes.UpdateOrderLimit;
using Evently.Modules.Ticketing.Domain.Orders;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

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

        LedgerExport export = (await Sender.Send(new GetLedgerLinesQuery(CommandHelpers.ActorId, organizationId, DateTime.UtcNow.Year))).Value;
        var lines = new List<LedgerLineResponse>();
        await foreach (LedgerLineResponse line in export.Lines)
        {
            lines.Add(line);
        }

        export.TimeZone.Should().Be("Europe/Berlin");
        lines.Sum(l => l.Gross).Should().Be(120m);
        lines.Should().OnlyContain(l => l.Kind == "Sale");
    }

    [Fact]
    public async Task Receipt_KeepsTheSellerAsItWasWhenTheOrderWasPlaced()
    {
        var organizationId = Guid.CreateVersion7();
        var tier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), tier, 10m, organizationId, price: 15m, startsAtUtc: DateTime.UtcNow.AddDays(5));
        Guid fan = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        await Sender.Send(new AddItemToCartCommand(fan, tier, 1m));
        Guid orderId = (await Sender.Send(new CreateOrderCommand(fan))).Value;
        await Sender.PayOrderAsync(PaymentSimulator, orderId, fan);

        // The seller later changes its legal name: documents already issued must not change.
        await Sender.SetSellerAsync(organizationId, canSellPaidTickets: true, legalName: "Completely Different Ltd");

        OrderReceiptResponse receipt = (await Sender.Send(new GetOrderReceiptQuery(orderId, fan))).Value;
        receipt.Seller!.LegalName.Should().Be("Test Promotions GmbH");
        receipt.TimeZone.Should().Be("Europe/Berlin");
    }

    [Fact]
    public async Task UnpaidOrders_HaveNoReceipt()
    {
        var tier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), tier, 10m, Guid.CreateVersion7(), price: 15m, startsAtUtc: DateTime.UtcNow.AddDays(5));
        Guid fan = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        await Sender.Send(new AddItemToCartCommand(fan, tier, 1m));
        Guid orderId = (await Sender.Send(new CreateOrderCommand(fan))).Value;

        Result<OrderReceiptResponse> pending = await Sender.Send(new GetOrderReceiptQuery(orderId, fan));

        pending.Error.Code.Should().Be("Orders.ReceiptNotIssued");
    }

    [Fact]
    public async Task ATierCannotExceedItsPerOrderLimit_EvenAcrossCartAdds()
    {
        var tier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), tier, 50m, Guid.CreateVersion7(), price: 15m, startsAtUtc: DateTime.UtcNow.AddDays(5));
        await Sender.Send(new UpdateTicketTypeOrderLimitCommand(tier, 4));
        Guid fan = await Sender.CreateCustomerAsync(Guid.CreateVersion7());

        (await Sender.Send(new AddItemToCartCommand(fan, tier, 3m))).IsSuccess.Should().BeTrue();
        Result second = await Sender.Send(new AddItemToCartCommand(fan, tier, 2m));

        second.Error.Code.Should().Be("TicketTypes.MaxPerOrderExceeded");
    }

    [Fact]
    public async Task FreeTickets_NeedNoSeller_AndThePaymentStepIsSkipped()
    {
        var organizationId = Guid.CreateVersion7();
        var tier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), tier, 50m, organizationId, price: 0m, startsAtUtc: DateTime.UtcNow.AddDays(5));
        await Sender.SetSellerAsync(organizationId, canSellPaidTickets: false);
        Guid fan = await Sender.CreateCustomerAsync(Guid.CreateVersion7());

        (await Sender.Send(new AddItemToCartCommand(fan, tier, 2m))).IsSuccess.Should().BeTrue();
        Result<Guid> order = await Sender.Send(new CreateOrderCommand(fan));

        order.IsSuccess.Should().BeTrue();
        Order saved = await DbContext.Set<Order>().SingleAsync(o => o.Id == order.Value);
        saved.Status.Should().Be(OrderStatus.Paid);
    }
}
