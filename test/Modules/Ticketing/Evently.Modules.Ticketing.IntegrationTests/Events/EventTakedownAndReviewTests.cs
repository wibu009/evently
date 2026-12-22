using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Carts;
using Evently.Modules.Ticketing.Application.Carts.AddItemToCart;
using Evently.Modules.Ticketing.Application.Events.CreateEvent;
using Evently.Modules.Ticketing.Application.Events.ReleaseSales;
using Evently.Modules.Ticketing.Application.Events.TakeDownEvent;
using Evently.Modules.Ticketing.Application.Orders.CreateOrder;
using Evently.Modules.Ticketing.Application.Payments.SyncReplicas;
using Evently.Modules.Ticketing.Application.Revenue.FeeAccounts;
using Evently.Modules.Ticketing.Application.Revenue.RecordSale;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Domain.Revenue;
using Evently.Modules.Ticketing.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Ticketing.IntegrationTests.Events;

public class EventTakedownAndReviewTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Takedown_ClosesCheckouts_AndRefundsPaidOrders()
    {
        var tier = Guid.CreateVersion7();
        var eventId = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(eventId, tier, 10m, Guid.CreateVersion7(), 20m, DateTime.UtcNow.AddDays(5));

        Guid payer = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        await Sender.Send(new AddItemToCartCommand(payer, tier, 1m));
        Guid paidOrder = (await Sender.Send(new CreateOrderCommand(payer))).Value;
        await PayOrderAsync(paidOrder);

        Guid browser = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        await Sender.Send(new AddItemToCartCommand(browser, tier, 1m));
        Guid pendingOrder = (await Sender.Send(new CreateOrderCommand(browser))).Value;

        (await Sender.Send(new TakeDownEventCommand(eventId, "Removed after a verified legal notice."))).IsSuccess.Should().BeTrue();
        // Redelivery must be harmless.
        (await Sender.Send(new TakeDownEventCommand(eventId, "Removed after a verified legal notice."))).IsSuccess.Should().BeTrue();

        List<Order> orders = await DbContext.Set<Order>().AsNoTracking().Where(o => o.Id == paidOrder || o.Id == pendingOrder).ToListAsync();
        orders.Single(o => o.Id == paidOrder).Status.Should().Be(OrderStatus.Refunded);
        orders.Single(o => o.Id == pendingOrder).Status.Should().Be(OrderStatus.Canceled);

        FakePayments.GetByOrderId(paidOrder)!.RefundCount.Should().Be(1);
        FakePayments.GetByOrderId(pendingOrder)!.Status.Should().Be(PaymentStatus.Canceled);
    }

    [Fact]
    public async Task FlaggedListings_CannotBeBought_UntilStaffClearThem()
    {
        var organizationId = Guid.CreateVersion7();
        var eventId = Guid.CreateVersion7();
        var tier = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, organizationId);
        await Sender.SetSellerAsync(organizationId, canSellPaidTickets: true);
        (await Sender.Send(new CreateEventCommand(
            eventId, organizationId, "Flagged night", "Description", "Somewhere", DateTime.UtcNow.AddDays(5), null,
            [new TicketTypeRequest(tier, eventId, "GA", 20m, "USD", 10m)],
            SalesHeldForReview: true))).IsSuccess.Should().BeTrue();
        Guid fan = await Sender.CreateCustomerAsync(Guid.CreateVersion7());

        Result held = await Sender.Send(new AddItemToCartCommand(fan, tier, 1m));
        (await Sender.Send(new ReleaseEventSalesCommand(eventId))).IsSuccess.Should().BeTrue();
        Result released = await Sender.Send(new AddItemToCartCommand(fan, tier, 1m));

        held.Error.Should().Be(CartErrors.EventUnderReview);
        released.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task TakeDownEvent_ShouldFreezeSalesInTicketing()
    {
        await CleanDatabaseAsync();
        var orgId = Guid.CreateVersion7();
        var eventId = Guid.CreateVersion7();
        var ticketTypeId = Guid.CreateVersion7();
        Guid customerId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());

        await Sender.CreateEventWithTicketTypeAsync(eventId, ticketTypeId, 5m, orgId, 30m);

        Result takedown = await Sender.Send(new TakeDownEventCommand(eventId, "Removed pending copyright claim."));
        takedown.IsSuccess.Should().BeTrue();

        Result add = await Sender.Send(new AddItemToCartCommand(customerId, ticketTypeId, 1m));
        add.Error.Should().Be(CartErrors.EventTakenDown);
    }

    [Fact]
    public async Task Checkout_ShouldBindPaymentToOrganizationConnectionReplica_AndBlockWhenFeeAccountIsBlocked()
    {
        await CleanDatabaseAsync();
        var orgId = Guid.CreateVersion7();
        var eventId = Guid.CreateVersion7();
        var ticketTypeId = Guid.CreateVersion7();
        var connectionId = Guid.CreateVersion7();
        Guid customerId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());

        await Sender.CreateEventWithTicketTypeAsync(eventId, ticketTypeId, 10m, orgId, 50m);
        (await Sender.Send(new ApplyPaymentConnectionChangedCommand(
            connectionId,
            orgId,
            "fake",
            Mode: 0,
            Status: 1,
            "USD",
            SplitsPlatformFee: false,
            ActiveFromUtc: DateTime.UtcNow,
            DateTime.UtcNow))).IsSuccess.Should().BeTrue();

        (await Sender.Send(new AddItemToCartCommand(customerId, ticketTypeId, 1m))).IsSuccess.Should().BeTrue();
        Result<Guid> order = await Sender.Send(new CreateOrderCommand(customerId));
        order.IsSuccess.Should().BeTrue();

        OrderPaymentReplica payment = await DbContext.Set<OrderPaymentReplica>()
            .AsNoTracking()
            .SingleAsync(p => p.OrderId == order.Value);
        payment.PaymentConnectionId.Should().Be(connectionId);
        FakePayments.GetByOrderId(order.Value)!.PaymentConnectionId.Should().Be(connectionId);

        Result<FeeAccountResponse> topUp = await Sender.Send(new TopUpFeeCreditsCommand(
            CommandHelpers.ActorId, orgId, "USD", 25m, "TOPUP-001"));
        topUp.IsSuccess.Should().BeTrue();
        topUp.Value.CreditBalance.Should().Be(25m);

        var account = SellerFeeAccount.Create(orgId, "EUR", FeeBillingMode.PrepaidCredits, DateTime.UtcNow);
        account.RecordFeeAccrued(10m, isVerified: false, autoSettled: false, DateTime.UtcNow);
        account.BillingBlocked.Should().BeTrue();
        DbContext.Add(account);
        await DbContext.SaveChangesAsync();

        Guid secondCustomer = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        Result blockedAdd = await Sender.Send(new AddItemToCartCommand(secondCustomer, ticketTypeId, 1m));
        blockedAdd.Error.Should().Be(CartErrors.OrganizerBillingBlocked);
    }

    [Fact]
    public async Task ANewConnection_GetsNoOrders_BeforeItsWaitingPeriodIsOver()
    {
        var organizationId = Guid.CreateVersion7();
        var tier = Guid.CreateVersion7();
        var current = Guid.CreateVersion7();
        var waiting = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), tier, 5m, organizationId, 20m, DateTime.UtcNow.AddDays(7));
        await ApplyConnectionAsync(current, organizationId, DateTime.UtcNow.AddDays(-1));
        await ApplyConnectionAsync(waiting, organizationId, DateTime.UtcNow.AddHours(23));

        (await BuyThroughAsync(tier)).Should().Be(current);

        // The same connection, once its time has come.
        await ApplyConnectionAsync(waiting, organizationId, DateTime.UtcNow.AddMinutes(-1));
        (await BuyThroughAsync(tier)).Should().Be(waiting);
    }

    private async Task ApplyConnectionAsync(Guid connectionId, Guid organizationId, DateTime activeFromUtc) =>
        (await Sender.Send(new ApplyPaymentConnectionChangedCommand(
            connectionId,
            organizationId,
            "fake",
            Mode: 0,
            Status: 1,
            "USD",
            SplitsPlatformFee: false,
            ActiveFromUtc: activeFromUtc,
            DateTime.UtcNow))).IsSuccess.Should().BeTrue();

    private async Task<Guid?> BuyThroughAsync(Guid ticketTypeId)
    {
        Guid fan = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        (await Sender.Send(new AddItemToCartCommand(fan, ticketTypeId, 1m))).IsSuccess.Should().BeTrue();
        Guid orderId = (await Sender.Send(new CreateOrderCommand(fan))).Value;

        return (await DbContext.Set<OrderPaymentReplica>().AsNoTracking().SingleAsync(p => p.OrderId == orderId)).PaymentConnectionId;
    }

    [Fact]
    public async Task DirectFeeSplittingConnection_CollectsPlatformFeeAtCheckout_SoNothingIsInvoiced()
    {
        var organizationId = Guid.CreateVersion7();
        var tier = Guid.CreateVersion7();
        var connectionId = Guid.CreateVersion7();

        // Above the yearly free allowance, so the sale carries a fee.
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), tier, 5m, organizationId, 12_000m, DateTime.UtcNow.AddDays(7));
        (await Sender.Send(new ApplyPaymentConnectionChangedCommand(
            connectionId,
            organizationId,
            "stripe-connect",
            Mode: 0,
            Status: 1,
            "USD",
            SplitsPlatformFee: true,
            ActiveFromUtc: DateTime.UtcNow,
            DateTime.UtcNow))).IsSuccess.Should().BeTrue();

        Guid fan = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        (await Sender.Send(new AddItemToCartCommand(fan, tier, 1m))).IsSuccess.Should().BeTrue();
        Guid orderId = (await Sender.Send(new CreateOrderCommand(fan))).Value;
        await PayOrderAsync(orderId);
        (await Sender.Send(new RecordSaleCommand(orderId))).IsSuccess.Should().BeTrue();

        OrderPaymentReplica payment = await DbContext.Set<OrderPaymentReplica>().AsNoTracking().SingleAsync(p => p.OrderId == orderId);
        Result<OrganizationFeeAccountOverviewResponse> fees = await Sender.Send(new GetOrganizationFeeAccountQuery(CommandHelpers.ActorId, organizationId));

        payment.PaymentConnectionId.Should().Be(connectionId);
        payment.PlatformFeeCollected.Should().BeGreaterThan(0);
        FakePayments.GetByOrderId(orderId)!.PlatformFeeCollected.Should().BeGreaterThan(0);
        fees.Value.Accounts.Should().NotContain(a => a.UnpaidFeeBalance > 0 || a.BillingBlocked);
    }
}
