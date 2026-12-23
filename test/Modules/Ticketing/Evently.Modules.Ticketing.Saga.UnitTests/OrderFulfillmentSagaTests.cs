using Evently.Modules.Ticketing.IntegrationEvents.Orders;
using Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;
using Evently.Modules.Ticketing.Presentation.Orders.Fulfillment;
using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Modules.Ticketing.Saga.UnitTests;

#pragma warning disable CA1515
public sealed class OrderFulfillmentSagaTests : IAsyncLifetime
#pragma warning restore CA1515
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private ServiceProvider _provider = null!;
    private ITestHarness _harness = null!;
    private ISagaStateMachineTestHarness<OrderFulfillmentSaga, OrderFulfillmentState> _saga = null!;

    public async Task InitializeAsync()
    {
        _provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg => cfg.AddSagaStateMachine<OrderFulfillmentSaga, OrderFulfillmentState>().InMemoryRepository())
            .BuildServiceProvider(true);

        _harness = _provider.GetRequiredService<ITestHarness>();
        _harness.TestTimeout = Timeout;
        await _harness.Start();

        _saga = _harness.GetSagaStateMachineHarness<OrderFulfillmentSaga, OrderFulfillmentState>();
    }

    public async Task DisposeAsync()
    {
        await _harness.Stop();
        await _provider.DisposeAsync();
    }

    private static DateTime Now => DateTime.UtcNow;

    private async Task<Guid> PlaceOrderAsync(bool isPaid = false)
    {
        var orderId = Guid.CreateVersion7();

        await _harness.Bus.Publish(new OrderCreatedIntegrationEvent(
            Guid.CreateVersion7(),
            Now,
            orderId,
            Guid.CreateVersion7(),
            100m,
            isPaid ? 100m : 0m,
            Now,
            isPaid ? null : Now.AddMinutes(15),
            isPaid,
            []));

        return orderId;
    }

    private async Task ShouldBeInAsync(Guid orderId, Func<OrderFulfillmentSaga, State> state)
    {
        Guid? found = await _saga.Exists(orderId, state(_saga.StateMachine), Timeout);
        found.Should().Be(orderId, $"the saga should be in state {state(_saga.StateMachine).Name}");
    }

    private Task PublishAsync<T>(T message)
        where T : class =>
        _harness.Bus.Publish(message);

    private Task<bool> PublishedAsync<T>(Guid orderId, Func<T, Guid> orderOf)
        where T : class =>
        _harness.Published.Any<T>(m => orderOf(m.Context.Message) == orderId);

    [Fact]
    public async Task NewOrder_ShouldWaitForPayment()
    {
        Guid orderId = await PlaceOrderAsync();

        await ShouldBeInAsync(orderId, s => s.AwaitingPayment);
    }

    [Fact]
    public async Task FreeOrder_ShouldGoStraightToTicketIssuance()
    {
        Guid orderId = await PlaceOrderAsync(isPaid: true);

        await ShouldBeInAsync(orderId, s => s.Paid);
        (await PublishedAsync<OrderTicketIssuanceRequestedIntegrationEvent>(orderId, m => m.OrderId)).Should().BeTrue();
    }

    [Fact]
    public async Task HappyPath_ShouldIssueTickets_ThenComplete()
    {
        Guid orderId = await PlaceOrderAsync();
        await ShouldBeInAsync(orderId, s => s.AwaitingPayment);

        await PublishAsync(new OrderPaymentSucceededIntegrationEvent(Guid.CreateVersion7(), Now, orderId, Guid.CreateVersion7(), false));
        await ShouldBeInAsync(orderId, s => s.Paid);
        (await PublishedAsync<OrderTicketIssuanceRequestedIntegrationEvent>(orderId, m => m.OrderId)).Should().BeTrue();

        await PublishAsync(new OrderTicketsIssuedIntegrationEvent(Guid.CreateVersion7(), Now, orderId));
        await ShouldBeInAsync(orderId, s => s.Fulfilled);
    }

    [Fact]
    public async Task DeclinedAttempt_ShouldKeepWaiting_AndRememberTheReason()
    {
        Guid orderId = await PlaceOrderAsync();
        await ShouldBeInAsync(orderId, s => s.AwaitingPayment);

        await PublishAsync(new OrderPaymentAttemptFailedIntegrationEvent(Guid.CreateVersion7(), Now, orderId, Guid.CreateVersion7(), "Card declined", 1));

        (await _saga.Consumed.Any<OrderPaymentAttemptFailedIntegrationEvent>()).Should().BeTrue();
        await ShouldBeInAsync(orderId, s => s.AwaitingPayment);

        OrderFulfillmentState? instance = _saga.Sagas.Contains(orderId);
        instance.PaymentAttempts.Should().Be(1);
        instance.LastPaymentFailure.Should().Be("Card declined");
    }

    [Fact]
    public async Task Deadline_ShouldRequestExpiry_ThenSettleAsExpired()
    {
        Guid orderId = await PlaceOrderAsync();
        await ShouldBeInAsync(orderId, s => s.AwaitingPayment);

        await PublishAsync(new OrderPaymentDeadlineReachedIntegrationEvent(Guid.CreateVersion7(), Now, orderId));
        await ShouldBeInAsync(orderId, s => s.Releasing);
        (await _harness.Published.Any<OrderReleaseRequestedIntegrationEvent>(m => m.Context.Message.OrderId == orderId && m.Context.Message.Kind == "Expire"))
            .Should().BeTrue();

        await PublishAsync(new OrderReleasedIntegrationEvent(Guid.CreateVersion7(), Now, orderId, "Expired"));
        await ShouldBeInAsync(orderId, s => s.Expired);
    }

    [Fact]
    public async Task CustomerPaidDuringRelease_ShouldIssueTickets_InsteadOfClosing()
    {
        Guid orderId = await PlaceOrderAsync();
        await ShouldBeInAsync(orderId, s => s.AwaitingPayment);
        await PublishAsync(new OrderPaymentDeadlineReachedIntegrationEvent(Guid.CreateVersion7(), Now, orderId));
        await ShouldBeInAsync(orderId, s => s.Releasing);

        await PublishAsync(new OrderPaymentSucceededIntegrationEvent(Guid.CreateVersion7(), Now, orderId, Guid.CreateVersion7(), false));

        await ShouldBeInAsync(orderId, s => s.Paid);
        (await PublishedAsync<OrderTicketIssuanceRequestedIntegrationEvent>(orderId, m => m.OrderId)).Should().BeTrue();
    }

    [Fact]
    public async Task CancelBeforePaying_ShouldReleaseTheOrder()
    {
        Guid orderId = await PlaceOrderAsync();
        await ShouldBeInAsync(orderId, s => s.AwaitingPayment);

        await PublishAsync(new OrderCancellationRequestedIntegrationEvent(Guid.CreateVersion7(), Now, orderId, "Changed my mind"));
        await ShouldBeInAsync(orderId, s => s.Releasing);
        (await _harness.Published.Any<OrderReleaseRequestedIntegrationEvent>(m => m.Context.Message.OrderId == orderId && m.Context.Message.Kind == "Cancel"))
            .Should().BeTrue();

        await PublishAsync(new OrderReleasedIntegrationEvent(Guid.CreateVersion7(), Now, orderId, "Canceled"));
        await ShouldBeInAsync(orderId, s => s.Canceled);
    }

    [Fact]
    public async Task CancelAfterFulfilment_ShouldRefund()
    {
        Guid orderId = await PlaceOrderAsync();
        await ShouldBeInAsync(orderId, s => s.AwaitingPayment);
        await PublishAsync(new OrderPaymentSucceededIntegrationEvent(Guid.CreateVersion7(), Now, orderId, Guid.CreateVersion7(), false));
        await ShouldBeInAsync(orderId, s => s.Paid);
        await PublishAsync(new OrderTicketsIssuedIntegrationEvent(Guid.CreateVersion7(), Now, orderId));
        await ShouldBeInAsync(orderId, s => s.Fulfilled);

        await PublishAsync(new OrderCancellationRequestedIntegrationEvent(Guid.CreateVersion7(), Now, orderId, "Can't make it"));
        await ShouldBeInAsync(orderId, s => s.Refunding);
        (await PublishedAsync<OrderRefundRequestedIntegrationEvent>(orderId, m => m.OrderId)).Should().BeTrue();

        await PublishAsync(new OrderRefundedIntegrationEvent(Guid.CreateVersion7(), Now, orderId));
        await ShouldBeInAsync(orderId, s => s.Refunded);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RefundedOutsideTheSaga_ShouldClose_WithoutASecondRefund(bool ticketsIssued)
    {
        Guid orderId = await PlaceOrderAsync(isPaid: true);
        await ShouldBeInAsync(orderId, s => s.Paid);
        if (ticketsIssued)
        {
            await PublishAsync(new OrderTicketsIssuedIntegrationEvent(Guid.CreateVersion7(), Now, orderId));
            await ShouldBeInAsync(orderId, s => s.Fulfilled);
        }

        await PublishAsync(new OrderRefundedIntegrationEvent(Guid.CreateVersion7(), Now, orderId));

        await ShouldBeInAsync(orderId, s => s.Refunded);
        (await _harness.Published.Any<OrderRefundRequestedIntegrationEvent>(m => m.Context.Message.OrderId == orderId)).Should().BeFalse();
    }

    [Fact]
    public async Task MoneyArrivingAfterExpiry_ShouldBeRefundedAutomatically()
    {
        Guid orderId = await PlaceOrderAsync();
        await ShouldBeInAsync(orderId, s => s.AwaitingPayment);
        await PublishAsync(new OrderPaymentDeadlineReachedIntegrationEvent(Guid.CreateVersion7(), Now, orderId));
        await ShouldBeInAsync(orderId, s => s.Releasing);
        await PublishAsync(new OrderReleasedIntegrationEvent(Guid.CreateVersion7(), Now, orderId, "Expired"));
        await ShouldBeInAsync(orderId, s => s.Expired);

        await PublishAsync(new OrderPaymentSucceededIntegrationEvent(Guid.CreateVersion7(), Now, orderId, Guid.CreateVersion7(), true));

        await ShouldBeInAsync(orderId, s => s.Refunding);
        (await PublishedAsync<OrderRefundRequestedIntegrationEvent>(orderId, m => m.OrderId)).Should().BeTrue();
    }

    [Fact]
    public async Task DuplicateDeadline_ShouldNotRequestASecondRelease()
    {
        Guid orderId = await PlaceOrderAsync();
        await ShouldBeInAsync(orderId, s => s.AwaitingPayment);

        await PublishAsync(new OrderPaymentDeadlineReachedIntegrationEvent(Guid.CreateVersion7(), Now, orderId));
        await ShouldBeInAsync(orderId, s => s.Releasing);
        await PublishAsync(new OrderPaymentDeadlineReachedIntegrationEvent(Guid.CreateVersion7(), Now, orderId));

        (await AsyncElementListExtensions.Take(_saga.Consumed.SelectAsync<OrderPaymentDeadlineReachedIntegrationEvent>(), 2).Count()).Should().Be(2);
        (await _harness.Published.SelectAsync<OrderReleaseRequestedIntegrationEvent>(m => m.Context.Message.OrderId == orderId).Count())
            .Should().Be(1);
        await ShouldBeInAsync(orderId, s => s.Releasing);
    }
}
