using Evently.Common.Domain;
using Evently.Common.Domain.Refunds;
using Evently.Modules.Ticketing.Application.Carts;
using Evently.Modules.Ticketing.Application.Carts.AddItemToCart;
using Evently.Modules.Ticketing.Application.Events;
using Evently.Modules.Ticketing.Application.Events.CancelEvent;
using Evently.Modules.Ticketing.Application.Events.ChangeRefundPolicy;
using Evently.Modules.Ticketing.Application.Events.RefundPaymentsForEvent;
using Evently.Modules.Ticketing.Application.Events.RescheduleEvent;
using Evently.Modules.Ticketing.Application.Events.TakeDownEvent;
using Evently.Modules.Ticketing.Application.Orders.CreateOrder;
using Evently.Modules.Ticketing.Application.Refunds.Notifications;
using Evently.Modules.Ticketing.Application.Tickets.CreateTicketBatch;
using Evently.Modules.Ticketing.Application.TicketTypes.AddTicketType;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Tickets;
using Evently.Modules.Ticketing.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Ticketing.IntegrationTests.Refunds;

/// <summary>Events that are canceled, removed or moved: buyers get their money without having to argue.</summary>
public class ClosedEventRefundTests(IntegrationTestWebAppFactory factory) : RefundScenario(factory)
{
    private async Task CancelAsync(Guid eventId)
    {
        (await Sender.Send(new CancelEventCommand(eventId))).IsSuccess.Should().BeTrue();
        (await Sender.Send(new RefundPaymentsForEventCommand(eventId))).IsSuccess.Should().BeTrue();
        (await Sender.Send(new RefundPaymentsForEventCommand(eventId))).IsSuccess.Should().BeTrue(); // redelivered
    }

    [Fact]
    public async Task ACanceledEvent_RefundsEverybody_EvenWithoutARefundPolicy()
    {
        Purchase purchase = await BuyAsync(price: 20m, policy: RefundPolicy.None);

        await CancelAsync(purchase.EventId);

        (await OrderAsync(purchase.OrderId)).Status.Should().Be(OrderStatus.Refunded);
        OrderRefund refund = (await RefundsOfAsync(purchase.OrderId)).Should().ContainSingle().Subject;
        refund.Should().BeEquivalentTo(new { Origin = OrderRefundOrigin.EventCanceled, Amount = 40m });
        SentToPayments(purchase.OrderId).Should().Be(40m);

        // Nobody can buy the places of an event that won't happen.
        (await AvailableAsync(purchase.TierId)).Should().Be(Stock - 2m);
        await Service<RefundNotices>().StartedAsync(refund.Id, CancellationToken.None);
        Service<RecordingEmailSender>().Sent.Should().Contain(m => m.TextBody.Contains("was canceled by the organizer") && m.TextBody.Contains("40 USD"));
    }

    [Fact]
    public async Task ACanceledEvent_AnswersARequestThatWasStillOpen()
    {
        Purchase purchase = await BuyAsync(policy: RefundPolicy.OnRequest);
        Guid requestId = (await AskAsync(purchase)).Value.Id;

        await CancelAsync(purchase.EventId);

        (await RefundsOfAsync(purchase.OrderId)).Single(r => r.Id == requestId).Status.Should().Be(OrderRefundStatus.Superseded);
        SentToPayments(purchase.OrderId).Should().Be(40m);
    }

    [Fact]
    public async Task AnOrderForTwoEvents_OnlyLosesTheTicketsOfTheCanceledOne()
    {
        var seller = Guid.CreateVersion7();
        Guid canceledEvent = Guid.CreateVersion7(), canceledTier = Guid.CreateVersion7(), otherEvent = Guid.CreateVersion7(), otherTier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(canceledEvent, canceledTier, Stock, seller, 30m, InDays(20));
        await Sender.CreateEventWithTicketTypeAsync(otherEvent, otherTier, Stock, seller, 50m, InDays(40));
        Guid buyer = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        Guid orderId = await OrderAsync(buyer, null, issueTickets: true, (canceledTier, 2m), (otherTier, 1m));

        await CancelAsync(canceledEvent);

        SentToPayments(orderId).Should().Be(60m);
        (await OrderAsync(orderId)).Status.Should().Be(OrderStatus.Paid);
        Guid left = (await TicketsOfAsync(orderId)).Should().ContainSingle().Subject;
        (await DbContext.Set<Ticket>().AsNoTracking().SingleAsync(t => t.Id == left)).EventId.Should().Be(otherEvent);

        await CancelAsync(otherEvent);
        SentToPayments(orderId).Should().Be(110m);
        (await OrderAsync(orderId)).Status.Should().Be(OrderStatus.Refunded);
    }

    [Fact]
    public async Task AnEventCanceledBeforeTheTicketsWereIssued_IsRefundedToo()
    {
        Purchase single = await BuyAsync(price: 20m, issueTickets: false);

        await CancelAsync(single.EventId);

        SentToPayments(single.OrderId).Should().Be(40m);
        (await OrderAsync(single.OrderId)).Status.Should().Be(OrderStatus.Refunded);

        // With a second event in the order, the tickets are issued first and those of the canceled one taken back.
        var seller = Guid.CreateVersion7();
        Guid canceledEvent = Guid.CreateVersion7(), canceledTier = Guid.CreateVersion7(), otherTier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(canceledEvent, canceledTier, Stock, seller, 30m, InDays(20));
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), otherTier, Stock, seller, 50m, InDays(40));
        Guid buyer = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        Guid orderId = await OrderAsync(buyer, null, issueTickets: false, (canceledTier, 1m), (otherTier, 1m));
        await CancelAsync(canceledEvent);
        SentToPayments(orderId).Should().Be(0m);

        (await Sender.Send(new CreateTicketBatchCommand(orderId))).IsSuccess.Should().BeTrue();
        (await Service<EventOrderCloser>().RefundAsync(orderId, CancellationToken.None)).IsSuccess.Should().BeTrue();

        SentToPayments(orderId).Should().Be(30m);
        (await TicketsOfAsync(orderId)).Should().ContainSingle();
    }

    [Fact]
    public async Task AnEventRemovedByEvently_RefundsItsBuyers_AndSaysWhy()
    {
        Purchase purchase = await BuyAsync(price: 20m);

        (await Sender.Send(new TakeDownEventCommand(purchase.EventId, "Verified legal notice"))).IsSuccess.Should().BeTrue();

        OrderRefund refund = (await RefundsOfAsync(purchase.OrderId)).Should().ContainSingle().Subject;
        refund.Origin.Should().Be(OrderRefundOrigin.EventTakenDown);
        (await TicketsOfAsync(purchase.OrderId)).Should().BeEmpty();
        await Service<RefundNotices>().StartedAsync(refund.Id, CancellationToken.None);
        Service<RecordingEmailSender>().Sent.Should().Contain(m => m.TextBody.Contains("Verified legal notice"));
    }

    [Fact]
    public async Task AMovedEvent_LetsEarlierBuyersOut_ButNotLaterOnes()
    {
        Purchase early = await BuyAsync(policy: RefundPolicy.None, startsInDays: 30);
        (await Sender.Send(new RescheduleEventCommand(early.EventId, InDays(60), null))).IsSuccess.Should().BeTrue();
        Guid lateBuyer = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        Guid lateOrder = await OrderAsync(lateBuyer, null, issueTickets: true, (early.TierId, 1m));

        (await AskAsync(early)).Value.Amount.Should().Be(40m);
        (await AskAsync(early with { BuyerId = lateBuyer, OrderId = lateOrder })).Error.Should().Be(OrderRefundErrors.NoRefunds);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AnEventThatIsOver_OrWontHappen_CannotBeBought(bool canceled)
    {
        var eventId = Guid.CreateVersion7();
        var tier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(eventId, tier, Stock, Guid.CreateVersion7(), 20m, InDays(10));
        Guid buyer = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        (await Sender.Send(new AddItemToCartCommand(buyer, tier, 1m))).IsSuccess.Should().BeTrue();

        if (canceled)
        {
            (await Sender.Send(new CancelEventCommand(eventId))).IsSuccess.Should().BeTrue();
        }
        else
        {
            await StartAtAsync(eventId, -2);
        }

        (await Sender.Send(new AddItemToCartCommand(buyer, tier, 1m))).Error.Should().Be(canceled ? CartErrors.EventCanceled : CartErrors.EventEnded);
        (await Sender.Send(new CreateOrderCommand(buyer))).IsFailure.Should().BeTrue();
        (await AvailableAsync(tier)).Should().Be(Stock);
    }

    [Fact]
    public async Task ThePolicy_OnlyBecomesMoreGenerous_HoweverMessagesArrive()
    {
        Purchase purchase = await BuyAsync(policy: RefundPolicy.ThirtyDays, startsInDays: 10);
        (await Sender.Send(new ChangeEventRefundPolicyCommand(purchase.EventId, RefundPolicy.OneDay))).IsSuccess.Should().BeTrue();
        (await Sender.Send(new ChangeEventRefundPolicyCommand(purchase.EventId, RefundPolicy.SevenDays))).IsSuccess.Should().BeTrue();

        (await DbContext.Set<Domain.Events.Event>().AsNoTracking().SingleAsync(e => e.Id == purchase.EventId)).RefundPolicy.Should().Be(RefundPolicy.OneDay);
        (await AskAsync(purchase)).Value.Status.Should().Be(nameof(OrderRefundStatus.Processing));
    }

    [Fact]
    public async Task ATierAddedAfterPublishing_CanBeBought_AndIsAddedOnce()
    {
        var eventId = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(eventId, Guid.CreateVersion7(), Stock, Guid.CreateVersion7(), 20m, InDays(10));
        var command = new AddTicketTypeCommand(Guid.CreateVersion7(), eventId, "Late tier", 35m, "USD", 5m, 4);

        (await Sender.Send(command)).IsSuccess.Should().BeTrue();
        (await Sender.Send(command)).IsSuccess.Should().BeTrue();

        Guid buyer = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        (await Sender.Send(new AddItemToCartCommand(buyer, command.TicketTypeId, 1m))).IsSuccess.Should().BeTrue();
        (await Sender.Send(command with { EventId = Guid.CreateVersion7(), TicketTypeId = Guid.CreateVersion7() })).IsFailure.Should().BeTrue();
    }
}
