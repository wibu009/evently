using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.Domain.UnitTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Payments.Domain.UnitTests.Payments;

public class PaymentRefundTests : BaseTest
{
    private static readonly DateTime Now = new(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);

    private static Payment PaidPayment()
    {
        var payment = Payment.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), 100m, "USD", "stripe", Now, Now.AddMinutes(15));
        payment.AttachGatewayPayment("stripe", "pi_1");
        payment.Succeed("pi_1", Now);
        payment.ClearDomainEvents();

        return payment;
    }

    private static PaymentRefund Refund() => PaymentRefund.Request(Guid.CreateVersion7(), PaidPayment(), 40m, Now);

    [Fact]
    public void AGatewayThatKeepsRefusing_IsTriedLessAndLess_ThenTheSellerHasToPay()
    {
        PaymentRefund refund = Refund();
        DateTime clock = Now;
        TimeSpan lastPause = TimeSpan.Zero;

        for (int attempt = 1; attempt < PaymentRefund.MaxGatewayAttempts; attempt++)
        {
            refund.RecordFailedAttempt("Balance too low", clock);
            refund.Status.Should().Be(PaymentRefundStatus.Pending);
            TimeSpan pause = refund.NextActionAtUtc!.Value - clock;
            pause.Should().BeGreaterThanOrEqualTo(lastPause).And.BeLessThanOrEqualTo(TimeSpan.FromHours(24));
            lastPause = pause;
            clock = refund.NextActionAtUtc.Value;
        }

        refund.RecordFailedAttempt("Balance too low", clock);

        refund.Status.Should().Be(PaymentRefundStatus.SellerMustPay);
        (clock - Now).Should().BeLessThan(TimeSpan.FromDays(4), "the buyer must not wait for weeks");
        AssertDomainEventWasPublished<PaymentRefundBookedDomainEvent>(refund);
    }

    [Fact]
    public void WaitingForTheBank_UsesUpNoAttempt()
    {
        PaymentRefund refund = Refund();

        refund.Postpone("Dispute", Now);

        refund.Attempts.Should().Be(0);
        refund.NextActionAtUtc.Should().Be(Now.AddDays(1));
    }

    [Fact]
    public void ARefundTheBankReturned_BecomesTheSellersDebt()
    {
        PaymentRefund refund = Refund();
        refund.Succeed("re_1", Now);

        refund.HandToSeller("Card closed", Now.AddDays(3));

        refund.Status.Should().Be(PaymentRefundStatus.SellerMustPay);
        refund.CompletedAtUtc.Should().BeNull();
        AssertDomainEventWasPublished<PaymentRefundBookedDomainEvent>(refund);
        AssertDomainEventWasPublished<PaymentRefundStatusChangedDomainEvent>(refund).Status.Should().Be(PaymentRefundStatus.SellerMustPay);
    }

    [Fact]
    public void OnlyWhatTheSellerOwes_CanBeConfirmedAsPaid()
    {
        PaymentRefund refund = Refund();
        refund.ConfirmPaidBySeller(Now).Error.Should().Be(PaymentErrors.RefundNotOwedBySeller);

        refund.HandToSeller("Bank transfer", Now);

        refund.ConfirmPaidBySeller(Now).IsSuccess.Should().BeTrue();
        refund.ConfirmPaidBySeller(Now).IsSuccess.Should().BeTrue();
        refund.Status.Should().Be(PaymentRefundStatus.SellerPaid);

        // A late message from the gateway does not reopen it.
        refund.HandToSeller("Late", Now);
        refund.Succeed("re_1", Now);
        refund.Status.Should().Be(PaymentRefundStatus.SellerPaid);
    }

    [Fact]
    public void Reminders_Stop_ButTheDebtDoesNot()
    {
        PaymentRefund refund = Refund();
        refund.HandToSeller("Bank transfer", Now);

        for (int i = 0; i < PaymentRefund.MaxReminders; i++)
        {
            refund.NextActionAtUtc.Should().NotBeNull();
            refund.RecordReminder(Now);
        }

        refund.NextActionAtUtc.Should().BeNull();
        refund.Status.Should().Be(PaymentRefundStatus.SellerMustPay);
    }

    [Fact]
    public void MoneyThatWentBackElsewhere_IsNeverBookedBeyondThePayment()
    {
        Payment payment = PaidPayment();
        payment.Refund(70m, Now);

        payment.RecordMoneyBack(100m, Now).Should().Be(30m);
        payment.RecordMoneyBack(100m, Now).Should().Be(0m);

        payment.IsFullyRefunded.Should().BeTrue();
        payment.RefundedAtUtc.Should().Be(Now);
    }

    [Fact]
    public void ALostDispute_StaysLost()
    {
        Payment payment = PaidPayment();
        payment.ApplyDispute(PaymentDisputeStatus.Open, Now);
        payment.ApplyDispute(PaymentDisputeStatus.Lost, Now);

        payment.ApplyDispute(PaymentDisputeStatus.Open, Now);

        payment.Dispute.Should().Be(PaymentDisputeStatus.Lost);
    }
}
