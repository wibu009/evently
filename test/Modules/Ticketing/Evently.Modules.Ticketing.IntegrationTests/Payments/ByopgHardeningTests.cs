using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Carts;
using Evently.Modules.Ticketing.Application.Carts.AddItemToCart;
using Evently.Modules.Ticketing.Application.Events.CreateEvent;
using Evently.Modules.Ticketing.Application.Events.ReleaseSales;
using Evently.Modules.Ticketing.Application.Events.TakeDownEvent;
using Evently.Modules.Ticketing.Application.Orders.CreateOrder;
using Evently.Modules.Ticketing.Application.Payments.Connections;
using Evently.Modules.Ticketing.Application.Payments.ApplyGatewayState;
using Evently.Modules.Ticketing.Application.Payments.ReconcilePayment;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Ticketing.IntegrationTests.Payments;

public class ByopgHardeningTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly GatewayCredentialsInput FakeCreds = new(
        SecretKey: null,
        PublishableKey: null,
        WebhookSecret: "whsec_test_1",
        ConnectedAccountId: null,
        ClientId: null,
        ApiKey: "fake_merchanta_123456",
        ChecksumKey: null,
        TerminalCode: null);

    private Task<Result<PaymentConnectionResponse>> ConnectAsync(Guid organizationId, GatewayCredentialsInput credentials) =>
        Sender.Send(new CreatePaymentConnectionCommand(
            CommandHelpers.ActorId, organizationId, PaymentConnectionProvider.Fake, PaymentConnectionMode.Test, "Gateway", ["USD"], credentials));

    [Fact]
    public async Task DisablingAndReconnecting_DoesNotSkipTheCooldown_WhileEventsAreOnSale()
    {
        var organizationId = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(
            Guid.CreateVersion7(), Guid.CreateVersion7(), 10m, organizationId, 20m, DateTime.UtcNow.AddDays(10));

        Result<PaymentConnectionResponse> first = await ConnectAsync(organizationId, FakeCreds);
        first.IsSuccess.Should().BeTrue();
        (await Sender.Send(new DisablePaymentConnectionCommand(CommandHelpers.ActorId, organizationId, first.Value.Id))).IsSuccess.Should().BeTrue();

        Result<PaymentConnectionResponse> second = await ConnectAsync(organizationId, FakeCreds with { ApiKey = "fake_attacker_999999" });

        second.Error.Should().Be(PaymentConnectionErrors.CooldownActive);
    }

    [Fact]
    public async Task Rotation_KeepsTheSameMerchant_AndRefusesAnotherAccount()
    {
        var organizationId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, organizationId);
        Result<PaymentConnectionResponse> connection = await ConnectAsync(organizationId, FakeCreds);

        Result<PaymentConnectionResponse> sameMerchant = await Sender.Send(new RotatePaymentConnectionCommand(
            CommandHelpers.ActorId, organizationId, connection.Value.Id, FakeCreds with { ApiKey = "fake_merchanta_777777" }));
        Result<PaymentConnectionResponse> otherMerchant = await Sender.Send(new RotatePaymentConnectionCommand(
            CommandHelpers.ActorId, organizationId, connection.Value.Id, FakeCreds with { ApiKey = "fake_merchantb_777777" }));

        sameMerchant.IsSuccess.Should().BeTrue();
        otherMerchant.Error.Should().Be(PaymentConnectionErrors.MerchantChanged);
    }

    [Fact]
    public async Task Webhooks_OnlyReachPaymentsOfTheirOwnConnection()
    {
        var tier = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(Guid.CreateVersion7(), tier, 10m, Guid.CreateVersion7(), 20m, DateTime.UtcNow.AddDays(5));
        Guid fan = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        await Sender.Send(new AddItemToCartCommand(fan, tier, 1m));
        Guid orderId = (await Sender.Send(new CreateOrderCommand(fan))).Value;
        await Sender.PayOrderAsync(PaymentSimulator, orderId, fan);
        string reference = (await DbContext.Set<Payment>().AsNoTracking().SingleAsync(p => p.OrderId == orderId)).TransactionReference!;

        Result<PaymentStatusResponse> foreign = await Sender.Send(
            new ReconcilePaymentCommand(TransactionReference: reference, PaymentConnectionId: Guid.CreateVersion7()));
        Result<PaymentStatusResponse> platform = await Sender.Send(new ReconcilePaymentCommand(TransactionReference: reference));

        foreign.Error.Should().Be(PaymentErrors.NotFoundByReference);
        platform.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Takedown_ClosesCheckouts_AndRefundsPaidOrders()
    {
        var tier = Guid.CreateVersion7();
        var eventId = Guid.CreateVersion7();
        await Sender.CreateEventWithTicketTypeAsync(eventId, tier, 10m, Guid.CreateVersion7(), 20m, DateTime.UtcNow.AddDays(5));

        Guid payer = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        await Sender.Send(new AddItemToCartCommand(payer, tier, 1m));
        Guid paidOrder = (await Sender.Send(new CreateOrderCommand(payer))).Value;
        await Sender.PayOrderAsync(PaymentSimulator, paidOrder, payer);

        Guid browser = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        await Sender.Send(new AddItemToCartCommand(browser, tier, 1m));
        Guid pendingOrder = (await Sender.Send(new CreateOrderCommand(browser))).Value;

        (await Sender.Send(new TakeDownEventCommand(eventId, "Removed after a verified legal notice."))).IsSuccess.Should().BeTrue();
        // Redelivery must be harmless.
        (await Sender.Send(new TakeDownEventCommand(eventId, "Removed after a verified legal notice."))).IsSuccess.Should().BeTrue();

        List<Order> orders = await DbContext.Set<Order>().AsNoTracking().Where(o => o.Id == paidOrder || o.Id == pendingOrder).ToListAsync();
        orders.Single(o => o.Id == paidOrder).Status.Should().Be(OrderStatus.Refunded);
        orders.Single(o => o.Id == pendingOrder).Status.Should().Be(OrderStatus.Canceled);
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
}
