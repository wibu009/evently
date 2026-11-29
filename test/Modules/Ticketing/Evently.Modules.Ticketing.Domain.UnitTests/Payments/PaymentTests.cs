using Evently.Common.Domain;
using Evently.Modules.Ticketing.Domain.Customers;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Domain.UnitTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Ticketing.Domain.UnitTests.Payments;

public class PaymentTests : BaseTest
{
    private const string Provider = "stripe";
    private const string Reference = "pi_test_123";
    private static readonly DateTime Now = new(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);

    private static Order CreateOrder()
    {
        var customer = Customer.Create(
            Guid.CreateVersion7(),
            Faker.Internet.Email(),
            Faker.Name.FirstName(),
            Faker.Name.LastName());

        return Order.Create(customer, Guid.CreateVersion7(), Now, Now.AddMinutes(15));
    }

    private static Payment CreatePayment(decimal amount = 100m) =>
        Payment.Create(CreateOrder(), amount, "USD", Provider, Now);

    private static Payment CreateSucceededPayment(decimal amount = 100m)
    {
        Payment payment = CreatePayment(amount);
        payment.AttachGatewayPayment(Provider, Reference);
        payment.Succeed(Reference, Now);
        payment.ClearDomainEvents();
        return payment;
    }

    [Fact]
    public void Create_ShouldStartPending_WithoutGatewayPayment_AndWithoutCharging()
    {
        Payment payment = CreatePayment();

        payment.Status.Should().Be(PaymentStatus.Pending);
        payment.Provider.Should().Be(Provider);
        payment.TransactionReference.Should().BeNull();
        payment.CreatedAtUtc.Should().Be(Now);

        // Creating a payment must never trigger a charge by itself.
        payment.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void AttachGatewayPayment_ShouldBeIdempotent_ForTheSameReference()
    {
        Payment payment = CreatePayment();

        payment.AttachGatewayPayment(Provider, Reference).IsSuccess.Should().BeTrue();
        payment.AttachGatewayPayment(Provider, Reference).IsSuccess.Should().BeTrue();

        payment.TransactionReference.Should().Be(Reference);
    }

    [Fact]
    public void AttachGatewayPayment_ShouldFail_ForADifferentReference()
    {
        Payment payment = CreatePayment();
        payment.AttachGatewayPayment(Provider, Reference);

        Result result = payment.AttachGatewayPayment(Provider, "pi_other");

        result.Error.Should().Be(PaymentErrors.GatewayPaymentAlreadyAttached);
    }

    [Fact]
    public void AttachGatewayPayment_ShouldFail_ForAnotherProvider()
    {
        Payment payment = CreatePayment();

        Result result = payment.AttachGatewayPayment("fake", Reference);

        result.IsFailure.Should().BeTrue();
        payment.TransactionReference.Should().BeNull();
    }

    [Fact]
    public void RecordFailedAttempt_ShouldKeepPaymentOpen_AndCountEachDistinctAttemptOnce()
    {
        Payment payment = CreatePayment();
        payment.AttachGatewayPayment(Provider, Reference);

        payment.RecordFailedAttempt("Card declined", "ch_1");
        payment.RecordFailedAttempt("Card declined", "ch_1"); // the same decline read twice
        payment.RecordFailedAttempt("Insufficient funds", "ch_2");

        payment.Status.Should().Be(PaymentStatus.Pending);
        payment.FailedAttempts.Should().Be(2);
        payment.FailureReason.Should().Be("Insufficient funds");
        payment.DomainEvents.OfType<PaymentAttemptFailedDomainEvent>().Should().HaveCount(2);
    }

    [Fact]
    public void Succeed_ShouldCapture_AndRaiseDomainEvent()
    {
        Payment payment = CreatePayment();
        payment.AttachGatewayPayment(Provider, Reference);

        Result result = payment.Succeed(Reference, Now);

        result.IsSuccess.Should().BeTrue();
        payment.Status.Should().Be(PaymentStatus.Succeeded);
        payment.PaidAtUtc.Should().Be(Now);

        PaymentSucceededDomainEvent domainEvent = AssertDomainEventWasPublished<PaymentSucceededDomainEvent>(payment);
        domainEvent.TransactionReference.Should().Be(Reference);
        domainEvent.ArrivedAfterOrderClosed.Should().BeFalse();
    }

    [Fact]
    public void Succeed_ShouldBeIdempotent_ForTheSameReference()
    {
        Payment payment = CreateSucceededPayment();

        Result result = payment.Succeed(Reference, Now.AddMinutes(1));

        result.IsSuccess.Should().BeTrue();
        payment.PaidAtUtc.Should().Be(Now);
        payment.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Succeed_ShouldRecordLateMoney_OnACanceledPayment_SoItCanBeRefunded()
    {
        Payment payment = CreatePayment();
        payment.AttachGatewayPayment(Provider, Reference);
        payment.Cancel(Now);

        Result result = payment.Succeed(Reference, Now.AddMinutes(20));

        result.IsSuccess.Should().BeTrue();
        payment.Status.Should().Be(PaymentStatus.Succeeded);
        AssertDomainEventWasPublished<PaymentSucceededDomainEvent>(payment).ArrivedAfterOrderClosed.Should().BeTrue();
    }

    [Fact]
    public void Cancel_ShouldOnlyApplyToPendingPayments()
    {
        Payment pending = CreatePayment();
        pending.Cancel(Now).IsSuccess.Should().BeTrue();
        pending.Status.Should().Be(PaymentStatus.Canceled);
        pending.Cancel(Now).IsSuccess.Should().BeTrue(); // idempotent

        Payment captured = CreateSucceededPayment();
        captured.Cancel(Now).Error.Should().Be(PaymentErrors.NotPending);
        captured.Status.Should().Be(PaymentStatus.Succeeded);
    }

    [Fact]
    public void Refund_ShouldFail_WhenPaymentWasNotCaptured()
    {
        Payment payment = CreatePayment();

        Result result = payment.Refund(10m, Now);

        result.Error.Should().Be(PaymentErrors.NotSucceeded);
    }

    [Fact]
    public void Refund_ShouldRaiseFullRefundEvent_WithItsOwnRefundId()
    {
        Payment payment = CreateSucceededPayment(100m);

        Result<Guid> result = payment.Refund(100m, Now);

        result.IsSuccess.Should().BeTrue();
        payment.IsFullyRefunded.Should().BeTrue();
        payment.RefundableAmount.Should().Be(0m);

        PaymentRefundedDomainEvent domainEvent = AssertDomainEventWasPublished<PaymentRefundedDomainEvent>(payment);
        domainEvent.RefundId.Should().Be(result.Value);
        domainEvent.Provider.Should().Be(Provider);
        domainEvent.RefundAmount.Should().Be(100m);
    }

    [Fact]
    public void Refund_TwoPartialRefundsOfTheSameAmount_ShouldGetDistinctRefundIds()
    {
        Payment payment = CreateSucceededPayment(100m);

        Guid first = payment.Refund(25m, Now).Value;
        Guid second = payment.Refund(25m, Now).Value;

        // Distinct ids = distinct gateway idempotency keys: both refunds are paid out.
        first.Should().NotBe(second);
        payment.AmountRefunded.Should().Be(50m);
        payment.DomainEvents.OfType<PaymentPartiallyRefundedDomainEvent>().Should().HaveCount(2);
    }

    [Fact]
    public void Refund_ShouldFail_WhenRefundingMoreThanRemains()
    {
        Payment payment = CreateSucceededPayment(100m);
        payment.Refund(80m, Now);

        Result result = payment.Refund(30m, Now);

        result.Error.Should().Be(PaymentErrors.NotEnoughFunds);
    }

    [Fact]
    public void Refund_ShouldFail_ForNonPositiveAmounts()
    {
        Payment payment = CreateSucceededPayment();

        payment.Refund(0m, Now).Error.Should().Be(PaymentErrors.InvalidRefundAmount);
        payment.Refund(-5m, Now).Error.Should().Be(PaymentErrors.InvalidRefundAmount);
    }

    [Fact]
    public void Refund_ShouldFail_WhenAlreadyFullyRefunded()
    {
        Payment payment = CreateSucceededPayment(100m);
        payment.Refund(100m, Now);

        Result result = payment.Refund(1m, Now);

        result.Error.Should().Be(PaymentErrors.AlreadyRefunded);
    }
}
