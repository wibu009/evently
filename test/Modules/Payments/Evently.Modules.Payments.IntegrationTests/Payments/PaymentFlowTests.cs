using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Payments.Application.Payments.ApplyGatewayState;
using Evently.Modules.Payments.Application.Payments.CreatePayment;
using Evently.Modules.Payments.Application.Payments.ReconcilePayment;
using Evently.Modules.Payments.Application.Payments.RefundPayment;
using Evently.Modules.Payments.Application.Payments.StartPayment;
using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Payments.IntegrationTests.Payments;

public class PaymentFlowTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private Task<Payment> GetPaymentAsync(Guid orderId) =>
        DbContext.Set<Payment>().AsNoTracking().SingleAsync(p => p.OrderId == orderId, CancellationToken.None);

    [Fact]
    public async Task CreatePayment_ShouldStartPending_WithoutGatewayReference()
    {
        await CleanDatabaseAsync();
        (Guid orderId, _, Guid paymentId) = await Sender.CreatePendingPaymentAsync(40m);

        Payment payment = await GetPaymentAsync(orderId);
        payment.Id.Should().Be(paymentId);
        payment.Status.Should().Be(PaymentStatus.Pending);
        payment.TransactionReference.Should().BeNull();
        payment.Amount.Should().Be(40m);
    }

    [Theory]
    [InlineData("fake")]
    [InlineData("Fake")]
    [InlineData(" FAKE ")]
    public async Task Payment_ShouldBePayableAndRefundable_HoweverTheCallerSpellsTheProvider(string provider)
    {
        await CleanDatabaseAsync();
        var organizationId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, organizationId);
        Guid customerId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());
        var orderId = Guid.CreateVersion7();

        Result<Guid> created = await Sender.Send(new CreatePaymentCommand(
            orderId, organizationId, customerId, 25m, "USD", provider, PaymentDueUtc: DateTime.UtcNow.AddMinutes(15)));
        PaymentStatusResponse status = await Sender.PayOrderAsync(PaymentSimulator, orderId, customerId);
        Result refund = await Sender.Send(new RefundPaymentCommand(CommandHelpers.ActorId, created.Value, null));

        status.OrderStatus.Should().Be("Paid");
        refund.IsSuccess.Should().BeTrue();
        Payment payment = await GetPaymentAsync(orderId);
        payment.Provider.Should().Be("fake");
        payment.IsFullyRefunded.Should().BeTrue();
    }

    [Theory]
    [InlineData("paypal")]
    [InlineData("unknown")]
    [InlineData("0")]
    public async Task CreatePayment_ShouldRefuseAProviderThatDoesNotExist(string provider)
    {
        await CleanDatabaseAsync();
        var orderId = Guid.CreateVersion7();

        Result<Guid> result = await Sender.Send(new CreatePaymentCommand(
            orderId, Guid.CreateVersion7(), Guid.CreateVersion7(), 25m, "USD", provider));

        result.Error.Should().Be(PaymentErrors.UnknownProvider);
        (await DbContext.Set<Payment>().AnyAsync(p => p.OrderId == orderId, CancellationToken.None)).Should().BeFalse();
    }

    [Fact]
    public async Task StartPayment_ShouldOpenOneSession_ForTheServerSideAmount()
    {
        await CleanDatabaseAsync();
        (Guid orderId, Guid customerId, _) = await Sender.CreatePendingPaymentAsync(40m);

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
        await CleanDatabaseAsync();
        (Guid orderId, _, _) = await Sender.CreatePendingPaymentAsync();
        Guid intruderId = await Sender.CreateCustomerAsync(Guid.CreateVersion7());

        Result<PaymentSessionResponse> result = await Sender.Send(new StartPaymentCommand(orderId, intruderId));

        result.Error.Should().Be(PaymentErrors.NotFoundForOrder(orderId));
    }

    [Fact]
    public async Task ApprovedPayment_ShouldMarkPaymentSucceeded()
    {
        await CleanDatabaseAsync();
        (Guid orderId, Guid customerId, _) = await Sender.CreatePendingPaymentAsync();

        PaymentStatusResponse status = await Sender.PayOrderAsync(PaymentSimulator, orderId, customerId);

        status.PaymentStatus.Should().Be(nameof(PaymentStatus.Succeeded));
        status.OrderStatus.Should().Be("Paid");

        Payment payment = await GetPaymentAsync(orderId);
        payment.PaidAtUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task DeclinedPayment_ShouldKeepPaymentPending_AndAllowRetry()
    {
        await CleanDatabaseAsync();
        (Guid orderId, Guid customerId, _) = await Sender.CreatePendingPaymentAsync();

        PaymentStatusResponse declined = await Sender.PayOrderAsync(PaymentSimulator, orderId, customerId, approve: false);

        declined.OrderStatus.Should().Be("Pending");
        declined.PaymentStatus.Should().Be(nameof(PaymentStatus.Pending));
        declined.FailedAttempts.Should().Be(1);
        declined.FailureReason.Should().NotBeNullOrWhiteSpace();

        PaymentStatusResponse approved = await Sender.PayOrderAsync(PaymentSimulator, orderId, customerId);

        approved.OrderStatus.Should().Be("Paid");
        approved.FailedAttempts.Should().Be(1);
    }

    [Fact]
    public async Task Reconcile_ShouldBeIdempotent()
    {
        await CleanDatabaseAsync();
        (Guid orderId, Guid customerId, _) = await Sender.CreatePendingPaymentAsync();
        await Sender.PayOrderAsync(PaymentSimulator, orderId, customerId);

        Result<PaymentStatusResponse> again = await Sender.Send(new ReconcilePaymentCommand(OrderId: orderId, CustomerId: customerId));

        again.IsSuccess.Should().BeTrue();
        again.Value.OrderStatus.Should().Be("Paid");
    }

    [Fact]
    public async Task StartPayment_ShouldBeRejected_OncePaymentSucceeded()
    {
        await CleanDatabaseAsync();
        (Guid orderId, Guid customerId, _) = await Sender.CreatePendingPaymentAsync();
        await Sender.PayOrderAsync(PaymentSimulator, orderId, customerId);

        Result<PaymentSessionResponse> result = await Sender.Send(new StartPaymentCommand(orderId, customerId));

        result.Error.Should().Be(PaymentErrors.SessionClosed);
    }

    [Fact]
    public async Task Should_DenyRefund_OfAnotherOrganizationsPayment()
    {
        await CleanDatabaseAsync();
        var orgId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, orgId);
        (_, _, Guid paymentId) = await Sender.CreatePendingPaymentAsync(organizationId: orgId);

        var rival = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(rival, Guid.CreateVersion7(), OrganizationRole.Finance);

        Result result = await Sender.Send(new RefundPaymentCommand(rival, paymentId, null));

        result.Error.Should().Be(OrganizationAccess.Denied);
    }
}
