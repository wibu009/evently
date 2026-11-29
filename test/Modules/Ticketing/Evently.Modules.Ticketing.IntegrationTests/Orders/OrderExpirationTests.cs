using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Carts.AddItemToCart;
using Evently.Modules.Ticketing.Application.Orders.CreateOrder;
using Evently.Modules.Ticketing.Application.Orders.ReleaseOrder;
using Evently.Modules.Ticketing.Application.Payments.StartPayment;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Ticketing.IntegrationTests.Orders;

public class OrderExpirationTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private async Task<(Guid CustomerId, Guid OrderId)> PlaceOrderAsync()
    {
        await CleanDatabaseAsync();

        Guid customerId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        var eventId = Guid.CreateVersion7();
        var ticketTypeId = Guid.CreateVersion7();

        await Sender.CreateEventWithTicketTypeAsync(eventId, ticketTypeId, 5m);
        await Sender.Send(new AddItemToCartCommand(customerId, ticketTypeId, 2m));

        Result<Guid> orderResult = await Sender.Send(new CreateOrderCommand(customerId));
        orderResult.IsSuccess.Should().BeTrue();

        return (customerId, orderResult.Value);
    }

    [Fact]
    public async Task Release_ShouldExpireOrder_AndCancelItsPayment()
    {
        (Guid customerId, Guid orderId) = await PlaceOrderAsync();
        await Sender.Send(new StartPaymentCommand(orderId, customerId));

        Result<ReleaseOutcome> result = await Sender.Send(new ReleaseOrderCommand(orderId, ReleaseKind.Expire, null));

        result.Value.Should().Be(ReleaseOutcome.Released);

        Order order = await DbContext.Set<Order>().AsNoTracking().SingleAsync(o => o.Id == orderId, CancellationToken.None);
        order.Status.Should().Be(OrderStatus.Expired);

        Payment payment = await DbContext.Set<Payment>().AsNoTracking().SingleAsync(p => p.OrderId == orderId, CancellationToken.None);
        payment.Status.Should().Be(PaymentStatus.Canceled);
    }

    [Fact]
    public async Task Release_ShouldCloseTheGatewaySession_SoTheCustomerCanNoLongerPay()
    {
        (Guid customerId, Guid orderId) = await PlaceOrderAsync();
        Result<PaymentSessionResponse> session = await Sender.Send(new StartPaymentCommand(orderId, customerId));

        await Sender.Send(new ReleaseOrderCommand(orderId, ReleaseKind.Expire, null));

        (await PaymentSimulator.CompleteAsync(session.Value.ClientSecret, approve: true)).Should().BeFalse();
    }

    [Fact]
    public async Task Release_ShouldRecordThePayment_InsteadOfExpiring_WhenTheCustomerAlreadyPaid()
    {
        (Guid customerId, Guid orderId) = await PlaceOrderAsync();
        Result<PaymentSessionResponse> session = await Sender.Send(new StartPaymentCommand(orderId, customerId));

        // Paid at the gateway, but the confirmation never reached Evently (closed tab, no webhook).
        await PaymentSimulator.CompleteAsync(session.Value.ClientSecret, approve: true);

        Result<ReleaseOutcome> result = await Sender.Send(new ReleaseOrderCommand(orderId, ReleaseKind.Expire, null));

        result.Value.Should().Be(ReleaseOutcome.PaidInstead);
        Order order = await DbContext.Set<Order>().AsNoTracking().SingleAsync(o => o.Id == orderId, CancellationToken.None);
        order.Status.Should().Be(OrderStatus.Paid);
    }

    [Fact]
    public async Task Release_ShouldBeIdempotent()
    {
        (_, Guid orderId) = await PlaceOrderAsync();
        await Sender.Send(new ReleaseOrderCommand(orderId, ReleaseKind.Expire, null));

        Result<ReleaseOutcome> result = await Sender.Send(new ReleaseOrderCommand(orderId, ReleaseKind.Expire, null));

        result.Value.Should().Be(ReleaseOutcome.AlreadyReleased);
    }

    [Fact]
    public async Task Release_ShouldNotApply_ToPaidOrders()
    {
        (Guid customerId, Guid orderId) = await PlaceOrderAsync();
        await Sender.PayOrderAsync(PaymentSimulator, orderId, customerId);

        Result<ReleaseOutcome> result = await Sender.Send(new ReleaseOrderCommand(orderId, ReleaseKind.Expire, null));

        result.Value.Should().Be(ReleaseOutcome.NotApplicable);
    }

    [Fact]
    public async Task Release_ShouldReturnFailure_WhenOrderDoesNotExist()
    {
        var orderId = Guid.CreateVersion7();

        Result<ReleaseOutcome> result = await Sender.Send(new ReleaseOrderCommand(orderId, ReleaseKind.Expire, null));

        result.Error.Should().Be(OrderErrors.NotFound(orderId));
    }
}
