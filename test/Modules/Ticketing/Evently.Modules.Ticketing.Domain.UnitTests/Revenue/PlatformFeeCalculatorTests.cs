using Evently.Common.Domain.Money;
using Evently.Modules.Ticketing.Domain.Revenue;
using FluentAssertions;

namespace Evently.Modules.Ticketing.Domain.UnitTests.Revenue;

public class PlatformFeeCalculatorTests
{
    private static readonly PlatformFeePolicy Policy = PlatformFeePolicy.For("USD"); // free to 10k, 2% + 0.25, cap 5%

    private static SaleLine Line(decimal gross, decimal quantity = 1) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), quantity, gross);

    [Fact]
    public void Sales_AreFree_BelowTheYearlyThreshold()
    {
        IReadOnlyList<LedgerAmounts> result = PlatformFeeCalculator.ForSale(Policy, 2_000m, [Line(100m, 2)]);

        result.Single().Fee.Should().Be(0m);
        result.Single().Net.Should().Be(100m);
    }

    [Fact]
    public void AboveTheThreshold_TicketsPayPercentPlusFixed()
    {
        // 2% of 100 + 0.25 x 2 tickets = 2.50
        IReadOnlyList<LedgerAmounts> result = PlatformFeeCalculator.ForSale(Policy, 20_000m, [Line(100m, 2)]);

        result.Single().Fee.Should().Be(2.50m);
        result.Single().Net.Should().Be(97.50m);
    }

    [Fact]
    public void TheFee_IsCappedAtFivePercent()
    {
        // 2% of 4 + 0.25 x 2 = 0.58, but the cap is 5% of 4 = 0.20
        IReadOnlyList<LedgerAmounts> result = PlatformFeeCalculator.ForSale(Policy, 20_000m, [Line(4m, 2)]);

        result.Single().Fee.Should().Be(0.20m);
    }

    [Fact]
    public void AnOrderCrossingTheThreshold_PaysOnlyOnItsShareAboveIt()
    {
        // 9 950 before + 200 order: 150 of 200 (75 %) is above the threshold. Full fee would be 4.25.
        IReadOnlyList<LedgerAmounts> result = PlatformFeeCalculator.ForSale(Policy, 9_950m, [Line(200m, 1)]);

        result.Single().Fee.Should().Be(3.19m);
    }

    [Fact]
    public void FreeTickets_NeverPayAFee()
    {
        IReadOnlyList<LedgerAmounts> result = PlatformFeeCalculator.ForSale(Policy, 50_000m, [Line(0m, 3), Line(50m)]);

        result[0].Fee.Should().Be(0m);
        result[1].Fee.Should().Be(1.25m);
    }

    [Fact]
    public void Discounts_AreSpreadOverItems_AndAddUpExactly()
    {
        IReadOnlyList<decimal> allocated = PlatformFeeCalculator.AllocateNet([10m, 10m, 10m], 20m, "USD");

        allocated.Sum().Should().Be(20m);
        allocated.Should().Equal(6.67m, 6.67m, 6.66m);
    }

    [Fact]
    public void Refunds_ReturnGrossAndFee_ProRata()
    {
        Guid a = Guid.NewGuid(), b = Guid.NewGuid();

        IReadOnlyList<RefundedLine> refund =
            PlatformFeeCalculator.ForRefund([RefundableLine.Untouched(a, 60m, 1.45m), RefundableLine.Untouched(b, 40m, 1.05m)], refundAmount: 50m, "USD");

        refund.Sum(r => r.Gross).Should().Be(-50m);
        refund.Sum(r => r.Fee).Should().Be(-1.25m);
        refund.Single(r => r.OrderItemId == a).Gross.Should().Be(-30m);
    }

    [Fact]
    public void ARefund_NeverExceedsWhatWasPaid()
    {
        IReadOnlyList<RefundedLine> refund =
            PlatformFeeCalculator.ForRefund([RefundableLine.Untouched(Guid.NewGuid(), 100m, 2.25m)], refundAmount: 100m, "USD");

        refund.Single().Gross.Should().Be(-100m);
        refund.Single().Fee.Should().Be(-2.25m);
    }

    [Theory]
    [InlineData("VND", 300_000_000, 500_000, 16_000)] // 2% of 500,000 + 6,000
    [InlineData("JPY", 2_000_000, 3_333, 107)] // 2% of 3,333 + 40 = 106.66, and yen have no decimals
    [InlineData("vnd", 200_000_000, 500_000, 0)] // still below the yearly allowance
    public void EveryCurrency_HasItsOwnAmounts_AndRounding(string currency, int grossBefore, int price, int expectedFee)
    {
        IReadOnlyList<LedgerAmounts> result = PlatformFeeCalculator.ForSale(PlatformFeePolicy.For(currency), grossBefore, [Line(price)]);

        result.Single().Fee.Should().Be(expectedFee);
    }

    [Fact]
    public void EverySupportedCurrency_IsPriced_OnTheSameScale()
    {
        foreach (Currency currency in Currencies.All)
        {
            var policy = PlatformFeePolicy.For(currency.Code);

            policy.Currency.Should().Be(currency.Code);
            Currencies.IsExact(policy.FixedPerPaidTicket, currency.Code).Should().BeTrue($"{currency.Code} must be able to express its fee");

            // USD: 10,000 / 0.25 = 40,000. A currency without its own amounts, or with a typo in one, falls out of the range.
            (policy.FreeRevenueThresholdPerYear / policy.FixedPerPaidTicket).Should().BeInRange(30_000m, 50_000m, currency.Code);
            (policy.FixedPerPaidTicket / currency.LowestPrice).Should().BeInRange(0.3m, 1m, currency.Code);
        }
    }

    [Fact]
    public void AWholeUnitCurrency_IsNeverSplitIntoFractions()
    {
        IReadOnlyList<decimal> allocated = PlatformFeeCalculator.AllocateNet([100m, 100m, 100m], 200m, "JPY");

        allocated.Should().Equal(67m, 67m, 66m);

        IReadOnlyList<RefundedLine> refund = PlatformFeeCalculator.ForRefund(
            [RefundableLine.Untouched(Guid.NewGuid(), 1_001m, 41m), RefundableLine.Untouched(Guid.NewGuid(), 1_000m, 40m)], refundAmount: 1_000m, "JPY");
        refund.Sum(r => r.Gross).Should().Be(-1_000m);
        refund.Should().OnlyContain(r => decimal.Truncate(r.Gross) == r.Gross && decimal.Truncate(r.Fee) == r.Fee);
    }
}
