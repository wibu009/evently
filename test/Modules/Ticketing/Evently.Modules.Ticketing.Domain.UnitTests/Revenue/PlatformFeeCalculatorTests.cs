using Evently.Modules.Ticketing.Domain.Revenue;
using FluentAssertions;

namespace Evently.Modules.Ticketing.Domain.UnitTests.Revenue;

public class PlatformFeeCalculatorTests
{
    private static readonly PlatformFeePolicy Policy = PlatformFeePolicy.Default; // free to 10k, 2% + 0.25, cap 5%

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
        IReadOnlyList<decimal> allocated = PlatformFeeCalculator.AllocateNet([10m, 10m, 10m], 20m);

        allocated.Sum().Should().Be(20m);
        allocated.Should().Equal(6.67m, 6.67m, 6.66m);
    }

    [Fact]
    public void Refunds_ReturnGrossAndFee_ProRata()
    {
        Guid a = Guid.NewGuid(), b = Guid.NewGuid();

        IReadOnlyList<(Guid OrderItemId, decimal Gross, decimal Fee)> refund =
            PlatformFeeCalculator.ForRefund([(a, 60m, 1.45m), (b, 40m, 1.05m)], paidAmount: 100m, refundAmount: 50m);

        refund.Sum(r => r.Gross).Should().Be(-50m);
        refund.Sum(r => r.Fee).Should().Be(-1.25m);
        refund.Single(r => r.OrderItemId == a).Gross.Should().Be(-30m);
    }

    [Fact]
    public void ARefund_NeverExceedsWhatWasPaid()
    {
        IReadOnlyList<(Guid OrderItemId, decimal Gross, decimal Fee)> refund =
            PlatformFeeCalculator.ForRefund([(Guid.NewGuid(), 100m, 2.25m)], paidAmount: 100m, refundAmount: 100m);

        refund.Single().Gross.Should().Be(-100m);
        refund.Single().Fee.Should().Be(-2.25m);
    }
}
