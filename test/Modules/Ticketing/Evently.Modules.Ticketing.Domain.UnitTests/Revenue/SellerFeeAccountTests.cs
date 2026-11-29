using Evently.Common.Domain;
using Evently.Modules.Ticketing.Domain.Revenue;
using Evently.Modules.Ticketing.Domain.UnitTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Ticketing.Domain.UnitTests.Revenue;

public class SellerFeeAccountTests : BaseTest
{
    private static readonly DateTime Now = new(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void UnverifiedOrganizer_WithoutCredits_ShouldBlockImmediatelyOnAccruedFee()
    {
        var account = SellerFeeAccount.Create(Guid.CreateVersion7(), "vnd", FeeBillingMode.PrepaidCredits, Now);

        account.Currency.Should().Be("VND");
        account.RecordFeeAccrued(5000m, isVerified: false, autoSettled: false, Now.AddMinutes(5));

        account.UnpaidFeeBalance.Should().Be(5000m);
        account.BillingBlocked.Should().BeTrue();

        Result settled = account.RecordSettlement(5000m, Now.AddMinutes(10));
        settled.IsSuccess.Should().BeTrue();
        account.UnpaidFeeBalance.Should().Be(0m);
        account.BillingBlocked.Should().BeFalse();
    }

    [Fact]
    public void VerifiedOrganizer_ShouldUseGracePeriod_BeforeBlockingAfterDeadline()
    {
        var account = SellerFeeAccount.Create(Guid.CreateVersion7(), "USD", FeeBillingMode.MonthlyInvoice, Now);

        account.RecordFeeAccrued(12.50m, isVerified: true, autoSettled: false, Now);

        account.BillingBlocked.Should().BeFalse();
        account.UnpaidFeeBalance.Should().Be(12.50m);
        account.GracePeriodEndsAtUtc.Should().Be(Now.AddDays(SellerFeeAccount.GracePeriodDays));

        account.EvaluateBlock(Now.AddDays(SellerFeeAccount.GracePeriodDays + 1));
        account.BillingBlocked.Should().BeTrue();
    }

    [Fact]
    public void TopUpCredits_And_Refund_ShouldOffsetUnpaidBalanceAndRestoreCredits()
    {
        var account = SellerFeeAccount.Create(Guid.CreateVersion7(), "USD", FeeBillingMode.PrepaidCredits, Now);
        account.TopUpCredits(10m, Now).IsSuccess.Should().BeTrue();

        account.RecordFeeAccrued(15m, isVerified: false, autoSettled: false, Now.AddMinutes(1));
        account.CreditBalance.Should().Be(0m);
        account.UnpaidFeeBalance.Should().Be(5m);
        account.BillingBlocked.Should().BeTrue();

        account.RecordFeeRefunded(8m, Now.AddMinutes(2));
        account.UnpaidFeeBalance.Should().Be(0m);
        account.CreditBalance.Should().Be(3m);
        account.BillingBlocked.Should().BeFalse();
    }
}
