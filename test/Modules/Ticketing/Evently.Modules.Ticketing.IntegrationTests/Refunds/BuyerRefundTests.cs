using Evently.Common.Domain;
using Evently.Common.Domain.Refunds;
using Evently.Modules.Ticketing.Application.Payments.SyncReplicas;
using Evently.Modules.Ticketing.Application.PromoCodes.CreatePromoCode;
using Evently.Modules.Ticketing.Application.Refunds;
using Evently.Modules.Ticketing.Application.Refunds.GetRefundOptions;
using Evently.Modules.Ticketing.Application.Refunds.RequestRefund;
using Evently.Modules.Ticketing.Application.Tickets.MarkTicketUsed;
using Evently.Modules.Ticketing.Application.Tickets.Transfers.AcceptTicketTransfer;
using Evently.Modules.Ticketing.Application.Tickets.Transfers.OfferTicketTransfer;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.PromoCodes;
using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.IntegrationTests.Abstractions;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Modules.Ticketing.IntegrationTests.Refunds;

/// <summary>What a buyer can do without anybody's help, and what they can't.</summary>
public class BuyerRefundTests(IntegrationTestWebAppFactory factory) : RefundScenario(factory)
{
    private readonly IntegrationTestWebAppFactory _factory = factory;

    [Fact]
    public async Task InTime_TheMoneyComesBackAtOnce_AndThePlacesGoBackOnSale()
    {
        Purchase purchase = await BuyAsync(price: 20m, quantity: 2m);

        Result<RefundResponse> refund = await AskAsync(purchase, reason: "Can't make it");

        refund.Value.Should().BeEquivalentTo(new { Status = nameof(OrderRefundStatus.Processing), Amount = 40m, Currency = "USD" });
        (await OrderAsync(purchase.OrderId)).Status.Should().Be(OrderStatus.Refunded);
        (await TicketsOfAsync(purchase.OrderId)).Should().BeEmpty();
        (await AvailableAsync(purchase.TierId)).Should().Be(Stock);
        SentToPayments(purchase.OrderId).Should().Be(40m);

        await PaymentsReportsAsync(purchase.OrderId, refund.Value.Id, 40m);
        (await RefundsOfAsync(purchase.OrderId)).Should().ContainSingle().Which.Status.Should().Be(OrderRefundStatus.Completed);
    }

    [Fact]
    public async Task OneTicketOfAnOrder_CanBeGivenBack_WhileTheOthersStayValid()
    {
        Purchase purchase = await BuyAsync(price: 20m, quantity: 3m);

        Result<RefundResponse> refund = await AskAsync(purchase, [purchase.TicketIds[1]]);

        refund.Value.Amount.Should().Be(20m);
        (await TicketsOfAsync(purchase.OrderId)).Should().Equal(purchase.TicketIds[0], purchase.TicketIds[2]);
        (await OrderAsync(purchase.OrderId)).Status.Should().Be(OrderStatus.Paid);
        (await AvailableAsync(purchase.TierId)).Should().Be(Stock - 2m);

        // The rest can still follow, and then the order is closed.
        (await AskAsync(purchase)).Value.Amount.Should().Be(40m);
        (await OrderAsync(purchase.OrderId)).Status.Should().Be(OrderStatus.Refunded);
        SentToPayments(purchase.OrderId).Should().Be(60m);
    }

    [Theory]
    [InlineData("USD", 10, 33)]
    [InlineData("JPY", 1001, 33)]
    [InlineData("VND", 100001, 15)]
    public async Task ADiscountedOrder_GivesBackWhatWasPaid_ToTheLastCent(string currency, int price, int percent)
    {
        var organizationId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, organizationId);
        string code = $"SAVE{Guid.NewGuid():N}"[..12].ToUpperInvariant();
        (await Sender.Send(new CreatePromoCodeCommand(
            CommandHelpers.ActorId, organizationId, code, (int)DiscountType.Percentage, percent, currency, 100, InDays(-1), InDays(30)))).IsSuccess.Should().BeTrue();
        Purchase purchase = await BuyAsync(price, 3m, currency: currency, promoCode: code, organizationId: organizationId);
        decimal paid = (await PaymentAsync(purchase.OrderId)).Amount;
        paid.Should().BeLessThan(3m * price);

        foreach (Guid ticket in purchase.TicketIds)
        {
            Result<RefundResponse> refund = await AskAsync(purchase, [ticket]);
            Common.Domain.Money.Currencies.IsExact(refund.Value.Amount, currency).Should().BeTrue();
        }

        SentToPayments(purchase.OrderId).Should().Be(paid);
    }

    [Fact]
    public async Task TooLateForThePolicy_TheOrganizerIsAsked_AndNothingMovesYet()
    {
        Purchase purchase = await BuyAsync(policy: RefundPolicy.SevenDays, startsInDays: 3);

        Result<RefundResponse> refund = await AskAsync(purchase, reason: "I'm ill");

        refund.Value.Status.Should().Be(nameof(OrderRefundStatus.Requested));
        (await TicketsOfAsync(purchase.OrderId)).Should().HaveCount(2);
        SentToPayments(purchase.OrderId).Should().Be(0m);

        // One question at a time.
        (await AskAsync(purchase)).Error.Should().Be(OrderRefundErrors.RequestPending);
    }

    [Fact]
    public async Task WhereNoRefundsWerePromised_TheBuyerIsToldSo()
    {
        Purchase purchase = await BuyAsync(policy: RefundPolicy.None);

        (await AskAsync(purchase)).Error.Should().Be(OrderRefundErrors.NoRefunds);
        (await RefundsOfAsync(purchase.OrderId)).Should().BeEmpty();
    }

    [Fact]
    public async Task SomebodyElsesOrder_LooksLikeAMissingOne()
    {
        Purchase purchase = await BuyAsync();
        Guid stranger = await Sender.CreateCustomerAsync(Guid.CreateVersion7());

        (await Sender.Send(new RequestRefundCommand(purchase.OrderId, stranger, null, null))).Error.Should().Be(OrderErrors.NotFound(purchase.OrderId));
        (await Sender.Send(new GetRefundOptionsQuery(purchase.OrderId, stranger))).Error.Should().Be(OrderErrors.NotFound(purchase.OrderId));
        (await TicketsOfAsync(purchase.OrderId)).Should().HaveCount(2);
    }

    [Fact]
    public async Task TicketsOfAnotherOrder_CannotBeSmuggledIn()
    {
        Purchase mine = await BuyAsync(price: 5m);
        Purchase other = await BuyAsync(price: 500m);

        (await AskAsync(mine, [mine.TicketIds[0], other.TicketIds[0]])).Error.Should().Be(OrderRefundErrors.NothingToRefund);

        (await TicketsOfAsync(other.OrderId)).Should().HaveCount(2);
        (await TicketsOfAsync(mine.OrderId)).Should().HaveCount(2);
    }

    [Fact]
    public async Task BadSelections_AreRejected()
    {
        Purchase purchase = await BuyAsync();

        (await AskAsync(purchase, [])).Error.Should().BeOfType<ValidationError>();
        (await AskAsync(purchase, [purchase.TicketIds[0], purchase.TicketIds[0]])).Error.Should().BeOfType<ValidationError>();
        (await AskAsync(purchase, reason: new string('x', OrderRefund.MaxTextLength + 1))).Error.Should().BeOfType<ValidationError>();
    }

    [Fact]
    public async Task UsedTickets_StayWithTheOrganizer()
    {
        Purchase purchase = await BuyAsync();
        (await Sender.Send(new MarkTicketUsedCommand(purchase.TicketIds[0], DateTime.UtcNow))).IsSuccess.Should().BeTrue();

        (await AskAsync(purchase, [purchase.TicketIds[0]])).Error.Should().Be(OrderRefundErrors.TicketUsed);
        (await AskAsync(purchase, [purchase.TicketIds[1]])).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task ATicketGivenToAFriend_CannotBeTakenBackThroughARefund()
    {
        Purchase purchase = await BuyAsync();
        Guid friend = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        string friendEmail = $"friend-{Guid.NewGuid():N}@evently.test";
        Result<Guid> offer = await Sender.Send(new OfferTicketTransferCommand(purchase.TicketIds[0], purchase.BuyerId, "me@evently.test", friendEmail, null));
        (await Sender.Send(new AcceptTicketTransferCommand(offer.Value, friend, friendEmail))).IsSuccess.Should().BeTrue();

        (await AskAsync(purchase, [purchase.TicketIds[0]])).Error.Should().Be(OrderRefundErrors.TicketTransferred);

        // The friend never paid for it.
        (await Sender.Send(new RequestRefundCommand(purchase.OrderId, friend, [purchase.TicketIds[0]], null))).Error.Should().Be(OrderErrors.NotFound(purchase.OrderId));
    }

    [Fact]
    public async Task AnOpenTransferOffer_EndsWithTheRefund()
    {
        Purchase purchase = await BuyAsync(quantity: 1m);
        Guid friend = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        string friendEmail = $"friend-{Guid.NewGuid():N}@evently.test";
        Result<Guid> offer = await Sender.Send(new OfferTicketTransferCommand(purchase.TicketIds[0], purchase.BuyerId, "me@evently.test", friendEmail, null));

        (await AskAsync(purchase)).IsSuccess.Should().BeTrue();

        (await Sender.Send(new AcceptTicketTransferCommand(offer.Value, friend, friendEmail))).IsFailure.Should().BeTrue();
    }

    [Fact]
    public async Task WhileTheBankDecidesOnADispute_NothingIsRefunded()
    {
        Purchase purchase = await BuyAsync();
        Guid paymentId = (await PaymentAsync(purchase.OrderId)).Id;
        (await Sender.Send(new ApplyPaymentDisputeCommand(paymentId, IsOpen: true))).IsSuccess.Should().BeTrue();

        (await AskAsync(purchase)).Error.Should().Be(OrderRefundErrors.DisputeOpen);
        (await Sender.Send(new GetRefundOptionsQuery(purchase.OrderId, purchase.BuyerId))).Value.Blocked.Should().Be(OrderRefundErrors.DisputeOpen.Code);

        await Sender.Send(new ApplyPaymentDisputeCommand(paymentId, IsOpen: false));
        (await AskAsync(purchase)).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task BeforeTheTicketsAreIssued_TheBuyerWaitsAMoment()
    {
        Purchase purchase = await BuyAsync(issueTickets: false);

        (await AskAsync(purchase)).Error.Should().Be(OrderRefundErrors.TicketsNotReady);
    }

    [Fact]
    public async Task FreeTickets_ComeBackWithoutMoney()
    {
        Purchase purchase = await BuyAsync(price: 0m, policy: RefundPolicy.None);

        Result<RefundResponse> refund = await AskAsync(purchase, [purchase.TicketIds[0]]);

        refund.Value.Should().BeEquivalentTo(new { Status = nameof(OrderRefundStatus.Completed), Amount = 0m });
        (await AvailableAsync(purchase.TierId)).Should().Be(Stock - 1m);
        SentToPayments(purchase.OrderId).Should().Be(0m);
    }

    [Fact]
    public async Task ParallelRefunds_OfTheSameTickets_PayOnce()
    {
        Purchase purchase = await BuyAsync(price: 20m, quantity: 2m);

        Result<RefundResponse>[] results = await Task.WhenAll(Enumerable.Range(0, 6).Select(async _ =>
        {
            using IServiceScope scope = _factory.Services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<ISender>()
                .Send(new RequestRefundCommand(purchase.OrderId, purchase.BuyerId, null, null));
        }));

        results.Count(r => r.IsSuccess).Should().Be(1);
        SentToPayments(purchase.OrderId).Should().Be(40m);
        (await AvailableAsync(purchase.TierId)).Should().Be(Stock);
    }

    [Fact]
    public async Task WhenPaymentsIsDown_TheRefundIsKept_AndSentLater()
    {
        Purchase purchase = await BuyAsync(price: 20m, quantity: 1m);
        FakePayments.Unreachable = true;
        Result<RefundResponse> refund = await AskAsync(purchase);
        FakePayments.Unreachable = false;

        refund.Value.Status.Should().Be(nameof(OrderRefundStatus.Processing));
        SentToPayments(purchase.OrderId).Should().Be(0m);

        // What the outbox does with the refund's own event.
        OrderRefund stored = (await Service<IOrderRefundRepository>().GetAsync(refund.Value.Id))!;
        (await Service<OrderRefunder>().HandOverAsync(stored, CancellationToken.None)).IsSuccess.Should().BeTrue();
        (await Service<OrderRefunder>().HandOverAsync(stored, CancellationToken.None)).IsSuccess.Should().BeTrue();

        SentToPayments(purchase.OrderId).Should().Be(20m);
    }

    [Fact]
    public async Task TheOptions_ShowEveryTicketWithItsAmount_AndWhatHappensToIt()
    {
        Purchase purchase = await BuyAsync(price: 20m, quantity: 2m);
        await Sender.Send(new MarkTicketUsedCommand(purchase.TicketIds[0], DateTime.UtcNow));

        RefundOptionsResponse options = (await Sender.Send(new GetRefundOptionsQuery(purchase.OrderId, purchase.BuyerId))).Value;

        options.Blocked.Should().BeNull();
        options.Refundable.Should().Be(40m);
        options.SellerContact.Should().Be("billing@evently.test");
        options.Tickets.Should().HaveCount(2).And.OnlyContain(t => t.Amount == 20m && t.Policy == nameof(RefundPolicy.SevenDays));
        options.Tickets.Single(t => t.TicketId == purchase.TicketIds[0]).Why.Should().Be(OrderRefundErrors.TicketUsed.Code);
        options.Tickets.Single(t => t.TicketId == purchase.TicketIds[1]).AutomaticUntilUtc.Should().BeCloseTo(InDays(23), TimeSpan.FromMinutes(5));
    }
}
