using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Application.Payments.ConfirmSellerRefund;
using Evently.Modules.Payments.Application.Payments.ExecuteRefund;
using Evently.Modules.Payments.Application.Payments.ReconcilePayment;
using Evently.Modules.Payments.Application.Payments.RefundOrderPayment;
using Evently.Modules.Payments.Application.Payments.RefundPayment;
using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.Infrastructure.Payments.FakeGateway;
using Evently.Modules.Payments.IntegrationTests.Abstractions;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Modules.Payments.IntegrationTests.Payments;

/// <summary>From "give it back" to the money being with the buyer, including everything that can go wrong at the gateway.</summary>
public class RefundLifecycleTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private readonly IntegrationTestWebAppFactory _factory = factory;

    private FakePaymentGateway Gateway => (FakePaymentGateway)PaymentSimulator;

    private sealed record Paid(Guid OrganizationId, Guid OrderId, Guid PaymentId, string Reference);

    private async Task<Paid> PaidAsync(decimal amount = 100m)
    {
        var organizationId = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(CommandHelpers.ActorId, organizationId);
        await Sender.SetSellerAsync(organizationId);
        (Guid orderId, Guid customerId, Guid paymentId) = await Sender.CreatePendingPaymentAsync(amount, organizationId: organizationId);
        await Sender.PayOrderAsync(PaymentSimulator, orderId, customerId);

        return new Paid(organizationId, orderId, paymentId, (await PaymentAsync(paymentId)).TransactionReference!);
    }

    private Task<Payment> PaymentAsync(Guid id) => DbContext.Set<Payment>().AsNoTracking().SingleAsync(p => p.Id == id);

    private Task<List<PaymentRefund>> RefundsAsync(Guid paymentId) =>
        DbContext.Set<PaymentRefund>().AsNoTracking().Where(r => r.PaymentId == paymentId).OrderBy(r => r.Id).ToListAsync();

    private async Task<Guid> RefundAsync(Paid paid, decimal amount, Guid? refundId = null)
    {
        Guid id = refundId ?? Guid.CreateVersion7();
        (await Sender.Send(new RefundOrderPaymentCommand(paid.OrderId, "Changed plans", id, amount))).IsSuccess.Should().BeTrue();

        return id;
    }

    private async Task ExecuteAsync(Paid paid, Guid refundId, decimal amount) =>
        (await Sender.Send(new ExecuteRefundCommand(paid.PaymentId, refundId, amount))).IsSuccess.Should().BeTrue();

    /// <summary>A webhook: only says that something changed, everything else is read from the gateway.</summary>
    private async Task WebhookAsync(Paid paid) =>
        (await Sender.Send(new ReconcilePaymentCommand(TransactionReference: paid.Reference))).IsSuccess.Should().BeTrue();

    private async Task<decimal> SentByGatewayAsync(Paid paid) => (await Gateway.GetMoneyBackAsync(paid.Reference)).Refunds.Sum(r => r.Amount);

    [Fact]
    public async Task TheSameRefund_AskedForAgain_IsOneRefund()
    {
        Paid paid = await PaidAsync();
        Guid refundId = await RefundAsync(paid, 30m);

        await RefundAsync(paid, 30m, refundId);
        await ExecuteAsync(paid, refundId, 30m);
        await ExecuteAsync(paid, refundId, 30m);

        (await PaymentAsync(paid.PaymentId)).AmountRefunded.Should().Be(30m);
        (await RefundsAsync(paid.PaymentId)).Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { Id = refundId, Amount = 30m, Status = PaymentRefundStatus.Succeeded, ProviderReference = $"fake_re_{refundId:N}" });
        (await SentByGatewayAsync(paid)).Should().Be(30m);
    }

    [Fact]
    public async Task ParallelRefunds_NeverPayMoreThanWasPaid()
    {
        Paid paid = await PaidAsync(100m);
        var repeated = Guid.CreateVersion7();

        Result[] results = await Task.WhenAll(Enumerable.Range(0, 8).Select(async i =>
        {
            using IServiceScope scope = _factory.Services.CreateScope();
            ISender sender = scope.ServiceProvider.GetRequiredService<ISender>();

            return i % 2 == 0
                ? await sender.Send(new RefundOrderPaymentCommand(paid.OrderId, null, repeated, 40m))
                : await sender.Send(new RefundPaymentCommand(CommandHelpers.ActorId, paid.PaymentId, 40m));
        }));

        results.Should().Contain(r => r.IsSuccess);
        Payment payment = await PaymentAsync(paid.PaymentId);
        payment.AmountRefunded.Should().BeLessThanOrEqualTo(100m);
        List<PaymentRefund> refunds = await RefundsAsync(paid.PaymentId);
        refunds.Sum(r => r.Amount).Should().Be(payment.AmountRefunded);
        refunds.Count(r => r.Id == repeated).Should().BeLessThanOrEqualTo(1);
    }

    [Fact]
    public async Task ARefundAboveWhatIsLeft_IsCutToTheRest()
    {
        Paid paid = await PaidAsync(100m);
        (await Sender.Send(new RefundPaymentCommand(CommandHelpers.ActorId, paid.PaymentId, 70m))).IsSuccess.Should().BeTrue();

        Guid refundId = await RefundAsync(paid, 50m);

        (await RefundsAsync(paid.PaymentId)).Single(r => r.Id == refundId).Amount.Should().Be(30m);
        (await PaymentAsync(paid.PaymentId)).IsFullyRefunded.Should().BeTrue();
    }

    [Fact]
    public async Task ARefusedRefund_StaysPending_AndIsTriedAgain()
    {
        Paid paid = await PaidAsync();
        Gateway.Simulate(paid.Reference, l => l.RefuseNext = new GatewayRefundResult(GatewayRefundOutcome.Refused, Reason: "Balance too low"));
        Guid refundId = await RefundAsync(paid, 100m);
        await ExecuteAsync(paid, refundId, 100m);

        PaymentRefund waiting = (await RefundsAsync(paid.PaymentId)).Single();
        waiting.Should().BeEquivalentTo(new { Status = PaymentRefundStatus.Pending, Attempts = 1, FailureReason = "Balance too low" });
        waiting.NextActionAtUtc.Should().NotBeNull();

        (await Sender.Send(new ProcessDueRefundCommand(refundId))).IsSuccess.Should().BeTrue();

        (await RefundsAsync(paid.PaymentId)).Single().Status.Should().Be(PaymentRefundStatus.Succeeded);
        (await SentByGatewayAsync(paid)).Should().Be(100m);
    }

    [Fact]
    public async Task WhereTheGatewayCannotRefund_TheSellerPays_AndConfirms()
    {
        Paid paid = await PaidAsync();
        Gateway.Simulate(paid.Reference, l => l.RefuseNext = new GatewayRefundResult(GatewayRefundOutcome.Failed, Reason: "Bank transfer"));
        Guid refundId = await RefundAsync(paid, 100m);
        await ExecuteAsync(paid, refundId, 100m);
        (await RefundsAsync(paid.PaymentId)).Single().Status.Should().Be(PaymentRefundStatus.SellerMustPay);

        // A reminder is no second attempt at the gateway.
        await Sender.Send(new ProcessDueRefundCommand(refundId));
        (await SentByGatewayAsync(paid)).Should().Be(0m);

        // Not for other organizations, nor for staff without access to the finances, nor for a refund of another payment.
        Guid rival = Guid.CreateVersion7(), doorStaff = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(rival, Guid.CreateVersion7());
        await Sender.JoinOrganizationAsync(doorStaff, paid.OrganizationId, OrganizationRole.DoorStaff);
        (await Sender.Send(new ConfirmSellerRefundCommand(rival, paid.PaymentId, refundId))).Error.Should().Be(OrganizationAccess.Denied);
        (await Sender.Send(new ConfirmSellerRefundCommand(doorStaff, paid.PaymentId, refundId))).Error.Should().Be(OrganizationAccess.Denied);
        Paid other = await PaidAsync();
        (await Sender.Send(new ConfirmSellerRefundCommand(CommandHelpers.ActorId, other.PaymentId, refundId))).Error.Should().Be(PaymentErrors.RefundNotFound);

        (await Sender.Send(new ConfirmSellerRefundCommand(CommandHelpers.ActorId, paid.PaymentId, refundId))).IsSuccess.Should().BeTrue();
        (await RefundsAsync(paid.PaymentId)).Single().Status.Should().Be(PaymentRefundStatus.SellerPaid);
    }

    [Fact]
    public async Task ARefundMadeInTheGatewaysDashboard_IsBookedOnce()
    {
        Paid paid = await PaidAsync();
        Gateway.Simulate(paid.Reference, l => l.Refunds.Add(new GatewayRefundRecord("re_dashboard", null, 25m, Failed: false)));

        await WebhookAsync(paid);
        await WebhookAsync(paid);

        (await PaymentAsync(paid.PaymentId)).AmountRefunded.Should().Be(25m);
        (await RefundsAsync(paid.PaymentId)).Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { Amount = 25m, Source = PaymentRefundSource.Provider, Status = PaymentRefundStatus.Succeeded, ProviderReference = "re_dashboard" });
    }

    [Fact]
    public async Task EventlysOwnRefund_IsNotBookedAgain_WhenTheGatewayReportsIt()
    {
        Paid paid = await PaidAsync();
        Guid refundId = await RefundAsync(paid, 40m);
        await ExecuteAsync(paid, refundId, 40m);

        await WebhookAsync(paid);

        (await PaymentAsync(paid.PaymentId)).AmountRefunded.Should().Be(40m);
        (await RefundsAsync(paid.PaymentId)).Should().ContainSingle();
    }

    [Fact]
    public async Task ARefundThatFailsDaysLater_BecomesTheSellersDebt()
    {
        Paid paid = await PaidAsync();
        Guid refundId = await RefundAsync(paid, 100m);
        await ExecuteAsync(paid, refundId, 100m);
        Gateway.Simulate(paid.Reference, l => l.Refunds[0] = l.Refunds[0] with { Failed = true, FailureReason = "Card closed" });

        await WebhookAsync(paid);

        (await RefundsAsync(paid.PaymentId)).Single().Should().BeEquivalentTo(new { Status = PaymentRefundStatus.SellerMustPay, FailureReason = "Card closed" });
    }

    [Fact]
    public async Task DuringADispute_NoMoneyLeaves_AndALostOneCoversTheWaitingRefund()
    {
        Paid paid = await PaidAsync();
        Guid refundId = await RefundAsync(paid, 60m);
        Gateway.Simulate(paid.Reference, l => l.Dispute = new GatewayDispute("dp_1", PaymentDisputeStatus.Open, 100m));
        await WebhookAsync(paid);

        await ExecuteAsync(paid, refundId, 60m);
        (await RefundsAsync(paid.PaymentId)).Single().Should().BeEquivalentTo(new { Status = PaymentRefundStatus.Pending, Attempts = 0 });
        (await Sender.Send(new RefundPaymentCommand(CommandHelpers.ActorId, paid.PaymentId, 10m))).Error.Should().Be(PaymentErrors.DisputeOpen);

        Gateway.Simulate(paid.Reference, l => l.Dispute = l.Dispute! with { Status = PaymentDisputeStatus.Lost });
        await WebhookAsync(paid);
        await WebhookAsync(paid);

        List<PaymentRefund> refunds = await RefundsAsync(paid.PaymentId);
        refunds.Should().HaveCount(2).And.OnlyContain(r => r.Status == PaymentRefundStatus.Succeeded);
        refunds.Single(r => r.Source == PaymentRefundSource.Dispute).Amount.Should().Be(40m);
        (await PaymentAsync(paid.PaymentId)).AmountRefunded.Should().Be(100m);
        (await SentByGatewayAsync(paid)).Should().Be(0m, "the bank already took the money");
    }

    [Fact]
    public async Task AfterAWonDispute_TheWaitingRefundIsSent()
    {
        Paid paid = await PaidAsync();
        Gateway.Simulate(paid.Reference, l => l.Dispute = new GatewayDispute("dp_1", PaymentDisputeStatus.Open, 100m));
        await WebhookAsync(paid);
        Guid refundId = await RefundAsync(paid, 60m);
        await ExecuteAsync(paid, refundId, 60m);

        Gateway.Simulate(paid.Reference, l => l.Dispute = l.Dispute! with { Status = PaymentDisputeStatus.Won });
        await WebhookAsync(paid);
        await Sender.Send(new ProcessDueRefundCommand(refundId));

        (await SentByGatewayAsync(paid)).Should().Be(60m);
        (await PaymentAsync(paid.PaymentId)).AmountRefunded.Should().Be(60m);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task NonsenseAmounts_AreRejected(int amount)
    {
        Paid paid = await PaidAsync();

        (await Sender.Send(new RefundOrderPaymentCommand(paid.OrderId, null, Guid.CreateVersion7(), amount))).IsFailure.Should().BeTrue();
        (await PaymentAsync(paid.PaymentId)).AmountRefunded.GetValueOrDefault().Should().Be(0m);
    }
}
