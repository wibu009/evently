using Evently.Common.Domain;
using Evently.Common.Domain.Refunds;
using Evently.Modules.Ticketing.Application.Payments.SyncReplicas;
using Evently.Modules.Ticketing.Application.Refunds.GetOrderRefunds;
using Evently.Modules.Ticketing.Application.Refunds.GetRefundRequests;
using Evently.Modules.Ticketing.Application.Refunds.RequestRefund;
using Evently.Modules.Ticketing.Application.Revenue.RecordRefund;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Revenue;
using Evently.Modules.Ticketing.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Ticketing.IntegrationTests.Refunds;

/// <summary>What Payments reports about the money, and how the books follow.</summary>
public class RefundMoneyTests(IntegrationTestWebAppFactory factory) : RefundScenario(factory)
{
    private Task<List<RevenueEntry>> LedgerAsync(Guid orderId, RevenueEntryKind kind) =>
        DbContext.Set<RevenueEntry>().AsNoTracking().Where(e => e.OrderId == orderId && e.Kind == kind).ToListAsync();

    [Fact]
    public async Task TicketsGivenBackOneByOne_BringTheBooksBackToZero()
    {
        Purchase purchase = await BuyAsync(price: 12_000m, quantity: 3m);
        foreach (Guid ticket in purchase.TicketIds)
        {
            RefundResponse refund = (await AskAsync(purchase, [ticket])).Value;
            await PaymentsReportsAsync(purchase.OrderId, refund.Id, refund.Amount);
            await Sender.Send(new RecordRefundCommand((await PaymentAsync(purchase.OrderId)).Id, refund.Id, refund.Amount)); // redelivered
        }

        List<RevenueEntry> sale = await LedgerAsync(purchase.OrderId, RevenueEntryKind.Sale);
        List<RevenueEntry> refunds = await LedgerAsync(purchase.OrderId, RevenueEntryKind.Refund);

        sale.Sum(e => e.Fee).Should().BePositive();
        refunds.Should().HaveCount(3).And.OnlyContain(e => e.Quantity == -1);
        (sale.Sum(e => e.Gross) + refunds.Sum(e => e.Gross)).Should().Be(0m);
        (sale.Sum(e => e.Fee) + refunds.Sum(e => e.Fee)).Should().Be(0m);
    }

    [Fact]
    public async Task WhenTheGatewayCannotPay_TheSellerOwesTheBuyer_UntilTheyConfirm()
    {
        Purchase purchase = await BuyAsync(price: 20m);
        RefundResponse refund = (await AskAsync(purchase)).Value;

        await PaymentsReportsAsync(purchase.OrderId, refund.Id, 40m, sellerMustPay: true);

        RefundTask task = (await Sender.Send(new GetRefundRequestsQuery(CommandHelpers.ActorId, purchase.OrganizationId))).Value.Should().ContainSingle().Subject;
        task.Should().BeEquivalentTo(new { RefundId = refund.Id, Status = "SellerMustPay", Amount = 40m });

        (await Sender.Send(new ApplyRefundStatusCommand(purchase.OrderId, refund.Id, SellerMustPay: false, PaidBySeller: true))).IsSuccess.Should().BeTrue();
        (await RefundsOfAsync(purchase.OrderId)).Single().Status.Should().Be(OrderRefundStatus.Completed);
        (await Sender.Send(new GetRefundRequestsQuery(CommandHelpers.ActorId, purchase.OrganizationId))).Value.Should().BeEmpty();
    }

    [Fact]
    public async Task ARefundTheBankSendsBack_IsOpenAgain()
    {
        Purchase purchase = await BuyAsync();
        RefundResponse refund = (await AskAsync(purchase)).Value;
        await PaymentsReportsAsync(purchase.OrderId, refund.Id, 40m);

        (await Sender.Send(new ApplyRefundStatusCommand(purchase.OrderId, refund.Id, SellerMustPay: true, PaidBySeller: false))).IsSuccess.Should().BeTrue();

        OrderRefund stored = (await RefundsOfAsync(purchase.OrderId)).Single();
        stored.Status.Should().Be(OrderRefundStatus.SellerMustPay);
        stored.CompletedAtUtc.Should().BeNull();
    }

    [Fact]
    public async Task AStatusThatOvertakesItsRefund_IsTriedAgain()
    {
        Purchase purchase = await BuyAsync();

        (await Sender.Send(new ApplyRefundStatusCommand(purchase.OrderId, Guid.CreateVersion7(), true, false))).Error.Should().Be(OrderRefundErrors.NotFound);
    }

    [Theory]
    [InlineData(RefundSource.Gateway, OrderRefundOrigin.Gateway)]
    [InlineData(RefundSource.Dispute, OrderRefundOrigin.Dispute)]
    internal async Task AllMoneyReturnedOutsideEvently_TakesTheTicketsBack(RefundSource source, OrderRefundOrigin origin)
    {
        Purchase purchase = await BuyAsync(price: 20m);

        await PaymentsReportsAsync(purchase.OrderId, Guid.CreateVersion7(), 40m, source: source);

        (await OrderAsync(purchase.OrderId)).Status.Should().Be(OrderStatus.Refunded);
        (await TicketsOfAsync(purchase.OrderId)).Should().BeEmpty();
        (await AvailableAsync(purchase.TierId)).Should().Be(Stock);
        (await RefundsOfAsync(purchase.OrderId)).Should().ContainSingle().Which.Should().BeEquivalentTo(new { Origin = origin, Status = OrderRefundStatus.Completed, Amount = 40m });
        SentToPayments(purchase.OrderId).Should().Be(0m);
    }

    [Fact]
    public async Task PartOfTheMoney_LeavesTheTicketsValid_AndNeverPaysMoreThanWasPaid()
    {
        Purchase purchase = await BuyAsync(price: 20m, quantity: 2m);
        var goodwill = Guid.CreateVersion7();
        await PaymentsReportsAsync(purchase.OrderId, goodwill, 25m, source: RefundSource.Gateway);

        (await TicketsOfAsync(purchase.OrderId)).Should().HaveCount(2);
        OrderRefundsResponse order = (await Sender.Send(new GetOrderRefundsQuery(CommandHelpers.ActorId, purchase.OrganizationId, purchase.OrderId))).Value;
        order.Should().BeEquivalentTo(new { Paid = 40m, Refundable = 15m });

        // The first ticket is worth 20, but only 15 are left.
        (await AskAsync(purchase, [purchase.TicketIds[0]])).Value.Amount.Should().Be(15m);
        (await AskAsync(purchase, [purchase.TicketIds[1]])).Value.Should().BeEquivalentTo(new { Amount = 0m, Status = nameof(OrderRefundStatus.Completed) });
        SentToPayments(purchase.OrderId).Should().Be(15m);
    }

    [Fact]
    public async Task TheSameReport_IsBookedOnce()
    {
        Purchase purchase = await BuyAsync(price: 20m, quantity: 2m);
        Guid paymentId = (await PaymentAsync(purchase.OrderId)).Id;
        var command = new ApplyPaymentRefundedCommand(paymentId, purchase.OrderId, Guid.CreateVersion7(), 10m, 10m, false, DateTime.UtcNow, Source: RefundSource.Gateway);

        (await Sender.Send(command)).IsSuccess.Should().BeTrue();
        (await Sender.Send(command)).IsSuccess.Should().BeTrue();

        (await RefundsOfAsync(purchase.OrderId)).Should().ContainSingle();
        (await LedgerAsync(purchase.OrderId, RevenueEntryKind.Refund)).Sum(e => e.Gross).Should().Be(-10m);
    }

    [Fact]
    public async Task FreeTicketsGivenBack_AreCounted_WithoutAPayment()
    {
        Purchase purchase = await BuyAsync(price: 0m, quantity: 2m, policy: RefundPolicy.None);
        RefundResponse refund = (await AskAsync(purchase, [purchase.TicketIds[0]])).Value;

        Result recorded = await Sender.Send(new RecordRefundCommand(null, refund.Id, 0m, OrderId: purchase.OrderId));

        recorded.IsSuccess.Should().BeTrue();
        (await LedgerAsync(purchase.OrderId, RevenueEntryKind.Refund)).Should().ContainSingle().Which.Quantity.Should().Be(-1);
    }

    [Fact]
    public async Task ARequest_NeverAsksForMoneyThatWentBackAlready()
    {
        Purchase purchase = await BuyAsync(price: 20m, quantity: 2m, policy: RefundPolicy.OnRequest);
        await PaymentsReportsAsync(purchase.OrderId, Guid.CreateVersion7(), 10m, source: RefundSource.Gateway);

        (await AskAsync(purchase)).Value.Should().BeEquivalentTo(new { Status = nameof(OrderRefundStatus.Requested), Amount = 30m });
    }
}
