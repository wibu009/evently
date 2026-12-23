using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Carts.AddItemToCart;
using Evently.Modules.Ticketing.Application.Orders.CreateOrder;
using Evently.Modules.Ticketing.Application.Orders.ReleaseOrder;
using Evently.Modules.Ticketing.Application.Orders.RequestOrderCancellation;
using Evently.Modules.Ticketing.Application.Orders.RestockOrderItems;
using Evently.Modules.Ticketing.Application.Payments.SyncReplicas;
using Evently.Modules.Ticketing.Application.Tickets.CreateTicketBatch;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Ticketing.IntegrationTests.Orders;

/// <summary>
/// Cancellation is requested by the customer and carried out by the fulfilment saga through
/// two idempotent steps: release (unpaid) or refund (paid). Each step is exercised directly.
/// </summary>
public class CancelOrderTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private async Task<(Guid CustomerId, Guid TicketTypeId, Guid OrderId)> PlaceOrderAsync(decimal quantity = 2m, DateTime? startsAtUtc = null)
    {
        await CleanDatabaseAsync();

        Guid customerId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        var eventId = Guid.CreateVersion7();
        var ticketTypeId = Guid.CreateVersion7();

        await Sender.CreateEventWithTicketTypeAsync(eventId, ticketTypeId, 5m, startsAtUtc: startsAtUtc);
        await Sender.Send(new AddItemToCartCommand(customerId, ticketTypeId, quantity));

        Result<Guid> orderResult = await Sender.Send(new CreateOrderCommand(customerId));
        orderResult.IsSuccess.Should().BeTrue();

        return (customerId, ticketTypeId, orderResult.Value);
    }

    [Fact]
    public async Task Request_ShouldReadAsNotFound_ForSomeoneElsesOrder()
    {
        (_, _, Guid orderId) = await PlaceOrderAsync();
        Guid intruderId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());

        Result result = await Sender.Send(new RequestOrderCancellationCommand(orderId, intruderId, null));

        result.Error.Should().Be(OrderErrors.NotFound(orderId));
        (await DbContext.Set<Order>().AsNoTracking().SingleAsync(o => o.Id == orderId, CancellationToken.None))
            .Status.Should().Be(OrderStatus.Pending);
    }

    [Fact]
    public async Task Request_ShouldBeAccepted_ForTheOwnersPendingOrder()
    {
        (Guid customerId, _, Guid orderId) = await PlaceOrderAsync();

        Result result = await Sender.Send(new RequestOrderCancellationCommand(orderId, customerId, "Changed my mind"));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Request_ShouldFail_WhenOrderIsAlreadyCanceled()
    {
        (Guid customerId, _, Guid orderId) = await PlaceOrderAsync();
        await Sender.Send(new ReleaseOrderCommand(orderId, ReleaseKind.Cancel, null));

        Result result = await Sender.Send(new RequestOrderCancellationCommand(orderId, customerId, null));

        result.Error.Should().Be(OrderErrors.AlreadyCanceled);
    }

    [Fact]
    public async Task ReleaseCancel_ShouldCancelPendingOrder_AndRestockInventory()
    {
        (_, Guid ticketTypeId, Guid orderId) = await PlaceOrderAsync();

        Result<ReleaseOutcome> released = await Sender.Send(new ReleaseOrderCommand(orderId, ReleaseKind.Cancel, "Changed my mind"));
        released.Value.Should().Be(ReleaseOutcome.Released);

        // Restocking is dispatched by the outbox after the release commits.
        Result restock = await Sender.Send(new RestockOrderItemsCommand(orderId));
        restock.IsSuccess.Should().BeTrue();

        Order order = await DbContext.Set<Order>().AsNoTracking().SingleAsync(o => o.Id == orderId, CancellationToken.None);
        order.Status.Should().Be(OrderStatus.Canceled);
        order.CancellationReason.Should().Be("Changed my mind");

        TicketType ticketType = await DbContext.Set<TicketType>().AsNoTracking().SingleAsync(t => t.Id == ticketTypeId, CancellationToken.None);
        ticketType.AvailableQuantity.Should().Be(5m);
    }

    // A paid order is no longer refunded by a command of its own: canceling it is a refund of all its tickets, under the
    // event's refund policy (BuyerRefundTests covers the rules).
    [Fact]
    public async Task Request_ShouldRefundAPaidOrder_InFull()
    {
        (Guid customerId, _, Guid orderId) = await PlaceOrderAsync(startsAtUtc: DateTime.UtcNow.AddDays(30));
        await PayOrderAsync(orderId);
        await Sender.Send(new CreateTicketBatchCommand(orderId));

        Result result = await Sender.Send(new RequestOrderCancellationCommand(orderId, customerId, "Changed my mind"));

        result.IsSuccess.Should().BeTrue();

        Order order = await DbContext.Set<Order>().AsNoTracking().SingleAsync(o => o.Id == orderId, CancellationToken.None);
        order.Status.Should().Be(OrderStatus.Refunded);
        KeyValuePair<Guid, decimal> sent = FakePayments.GetByOrderId(orderId)!.Refunds.Should().ContainSingle().Subject;

        OrderPaymentReplica replica = await DbContext.Set<OrderPaymentReplica>().AsNoTracking().SingleAsync(p => p.OrderId == orderId, CancellationToken.None);
        sent.Value.Should().Be(replica.Amount);
        (await Sender.Send(new ApplyPaymentRefundedCommand(replica.Id, orderId, sent.Key, replica.Amount, replica.Amount, IsFullyRefunded: true, DateTime.UtcNow)))
            .IsSuccess.Should().BeTrue();

        OrderPaymentReplica payment = await DbContext.Set<OrderPaymentReplica>().AsNoTracking().SingleAsync(p => p.OrderId == orderId, CancellationToken.None);
        payment.AmountRefunded.Should().Be(payment.Amount);
        payment.RefundedAtUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task Request_ShouldNotRefundTwice()
    {
        (Guid customerId, _, Guid orderId) = await PlaceOrderAsync(startsAtUtc: DateTime.UtcNow.AddDays(30));
        await PayOrderAsync(orderId);
        await Sender.Send(new CreateTicketBatchCommand(orderId));
        await Sender.Send(new RequestOrderCancellationCommand(orderId, customerId, null));

        Result again = await Sender.Send(new RequestOrderCancellationCommand(orderId, customerId, null));

        again.Error.Should().Be(OrderErrors.AlreadyRefunded);
        FakePayments.GetByOrderId(orderId)!.RefundCount.Should().Be(1);
    }
}
