using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Carts.AddItemToCart;
using Evently.Modules.Ticketing.Application.Orders.CreateOrder;
using Evently.Modules.Ticketing.Application.Payments.ApplyGatewayState;
using Evently.Modules.Ticketing.Application.Payments.ReconcilePayment;
using Evently.Modules.Ticketing.Application.Payments.StartPayment;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Ticketing.IntegrationTests.Orders;

public class PaymentFlowTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private async Task<(Guid CustomerId, Guid OrderId)> PlaceOrderAsync(decimal quantity = 2m)
    {
        await CleanDatabaseAsync();

        Guid customerId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        var eventId = Guid.CreateVersion7();
        var ticketTypeId = Guid.CreateVersion7();

        await Sender.CreateEventWithTicketTypeAsync(eventId, ticketTypeId, 10m);
        await Sender.Send(new AddItemToCartCommand(customerId, ticketTypeId, quantity));

        Result<Guid> orderResult = await Sender.Send(new CreateOrderCommand(customerId));
        orderResult.IsSuccess.Should().BeTrue();

        return (customerId, orderResult.Value);
    }

    private Task<Order> GetOrderAsync(Guid orderId) =>
        DbContext.Set<Order>().AsNoTracking().SingleAsync(o => o.Id == orderId, CancellationToken.None);

    private Task<Payment> GetPaymentAsync(Guid orderId) =>
        DbContext.Set<Payment>().AsNoTracking().SingleAsync(p => p.OrderId == orderId, CancellationToken.None);

    [Fact]
    public async Task Checkout_ShouldNotCharge_UntilTheCustomerPays()
    {
        (_, Guid orderId) = await PlaceOrderAsync();

        Order order = await GetOrderAsync(orderId);
        Payment payment = await GetPaymentAsync(orderId);

        order.Status.Should().Be(OrderStatus.Pending);
        order.PaymentDueUtc.Should().NotBeNull();
        payment.Status.Should().Be(PaymentStatus.Pending);
        payment.TransactionReference.Should().BeNull();
        payment.Amount.Should().Be(order.TotalPrice - order.DiscountAmount);
    }

    [Fact]
    public async Task StartPayment_ShouldOpenOneSession_ForTheServerSideAmount()
    {
        (Guid customerId, Guid orderId) = await PlaceOrderAsync();

        Result<PaymentSessionResponse> first = await Sender.Send(new StartPaymentCommand(orderId, customerId));
        Result<PaymentSessionResponse> second = await Sender.Send(new StartPaymentCommand(orderId, customerId));

        first.IsSuccess.Should().BeTrue();
        second.Value.ClientSecret.Should().Be(first.Value.ClientSecret);

        Payment payment = await GetPaymentAsync(orderId);
        first.Value.Amount.Should().Be(payment.Amount);
        payment.TransactionReference.Should().NotBeNull();
    }

    [Fact]
    public async Task StartPayment_ShouldReadAsNotFound_ForSomeoneElsesOrder()
    {
        (_, Guid orderId) = await PlaceOrderAsync();
        Guid intruderId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());

        Result<PaymentSessionResponse> result = await Sender.Send(new StartPaymentCommand(orderId, intruderId));

        result.Error.Should().Be(OrderErrors.NotFound(orderId));
    }

    [Fact]
    public async Task ApprovedPayment_ShouldMarkOrderPaid()
    {
        (Guid customerId, Guid orderId) = await PlaceOrderAsync();

        PaymentStatusResponse status = await Sender.PayOrderAsync(PaymentSimulator, orderId, customerId);

        status.PaymentStatus.Should().Be(nameof(PaymentStatus.Succeeded));
        status.OrderStatus.Should().Be(nameof(OrderStatus.Paid));

        Payment payment = await GetPaymentAsync(orderId);
        payment.PaidAtUtc.Should().NotBeNull();
        (await GetOrderAsync(orderId)).Status.Should().Be(OrderStatus.Paid);
    }

    [Fact]
    public async Task DeclinedPayment_ShouldKeepOrderOpen_AndAllowRetry()
    {
        (Guid customerId, Guid orderId) = await PlaceOrderAsync();

        PaymentStatusResponse declined = await Sender.PayOrderAsync(PaymentSimulator, orderId, customerId, approve: false);

        declined.OrderStatus.Should().Be(nameof(OrderStatus.Pending));
        declined.PaymentStatus.Should().Be(nameof(PaymentStatus.Pending));
        declined.FailedAttempts.Should().Be(1);
        declined.FailureReason.Should().NotBeNullOrWhiteSpace();

        PaymentStatusResponse approved = await Sender.PayOrderAsync(PaymentSimulator, orderId, customerId);

        approved.OrderStatus.Should().Be(nameof(OrderStatus.Paid));
        approved.FailedAttempts.Should().Be(1);
    }

    [Fact]
    public async Task Reconcile_ShouldBeIdempotent()
    {
        (Guid customerId, Guid orderId) = await PlaceOrderAsync();
        await Sender.PayOrderAsync(PaymentSimulator, orderId, customerId);

        Result<PaymentStatusResponse> again = await Sender.Send(new ReconcilePaymentCommand(OrderId: orderId, CustomerId: customerId));

        again.IsSuccess.Should().BeTrue();
        again.Value.OrderStatus.Should().Be(nameof(OrderStatus.Paid));
    }

    [Fact]
    public async Task StartPayment_ShouldBeRejected_OnceTheOrderIsPaid()
    {
        (Guid customerId, Guid orderId) = await PlaceOrderAsync();
        await Sender.PayOrderAsync(PaymentSimulator, orderId, customerId);

        Result<PaymentSessionResponse> result = await Sender.Send(new StartPaymentCommand(orderId, customerId));

        result.Error.Should().Be(OrderErrors.AlreadyPaid);
    }
}
