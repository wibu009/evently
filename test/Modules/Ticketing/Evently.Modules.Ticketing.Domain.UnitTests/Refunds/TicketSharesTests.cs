using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Revenue;
using FluentAssertions;

namespace Evently.Modules.Ticketing.Domain.UnitTests.Refunds;

public class TicketSharesTests
{
    private static (Guid, Guid)[] TicketsOf(Guid ticketTypeId, int count) =>
        [.. Enumerable.Range(0, count).Select(_ => (Guid.CreateVersion7(), ticketTypeId))];

    [Theory]
    [InlineData("USD", 3, 30, "20.00")]
    [InlineData("USD", 7, 70, "33.33")]
    [InlineData("JPY", 3, 3000, "2000")]
    [InlineData("VND", 6, 600000, "499999")]
    public void TheShares_AddUpToWhatWasPaid_InWholeAmountsOfTheCurrency(string currency, int quantity, int listPrice, string paidAmount)
    {
        decimal paid = decimal.Parse(paidAmount, System.Globalization.CultureInfo.InvariantCulture);
        var tier = Guid.CreateVersion7();

        IReadOnlyList<TicketShare> shares = TicketShares.Of(
            [new OrderLine(Guid.CreateVersion7(), tier, quantity, listPrice)], paid, currency, TicketsOf(tier, quantity));

        shares.Should().HaveCount(quantity);
        shares.Sum(s => s.Amount).Should().Be(paid);
        shares.Should().OnlyContain(s => Common.Domain.Money.Currencies.IsExact(s.Amount, currency));
        (shares.Max(s => s.Amount) - shares.Min(s => s.Amount)).Should().BeLessThanOrEqualTo(currency == "USD" ? 0.01m : 1m);
    }

    [Fact]
    public void ADiscount_IsSharedByPrice_AndFreeTicketsStayFree()
    {
        Guid vip = Guid.CreateVersion7(), standard = Guid.CreateVersion7(), free = Guid.CreateVersion7();
        (Guid, Guid)[] tickets = [.. TicketsOf(vip, 1), .. TicketsOf(standard, 2), .. TicketsOf(free, 1)];

        // 100 + 2 × 50 with half off.
        IReadOnlyList<TicketShare> shares = TicketShares.Of(
            [
                new OrderLine(Guid.CreateVersion7(), vip, 1, 100m),
                new OrderLine(Guid.CreateVersion7(), standard, 2, 100m),
                new OrderLine(Guid.CreateVersion7(), free, 1, 0m)
            ],
            100m,
            "USD",
            tickets);

        shares.Single(s => s.TicketTypeId == vip).Amount.Should().Be(50m);
        shares.Where(s => s.TicketTypeId == standard).Should().OnlyContain(s => s.Amount == 25m);
        shares.Single(s => s.TicketTypeId == free).Amount.Should().Be(0m);
    }

    [Fact]
    public void AShare_DoesNotDependOnTheOrderTheTicketsAreReadIn()
    {
        var tier = Guid.CreateVersion7();
        (Guid, Guid)[] tickets = TicketsOf(tier, 3);
        OrderLine[] lines = [new(Guid.CreateVersion7(), tier, 3, 30m)];

        IReadOnlyList<TicketShare> once = TicketShares.Of(lines, 10m, "USD", tickets);
        IReadOnlyList<TicketShare> again = TicketShares.Of(lines, 10m, "USD", tickets.Reverse());

        again.Should().BeEquivalentTo(once);
    }

    [Fact]
    public void RefundingTicketByTicket_BooksExactlyTheSale_FeeIncluded()
    {
        var item = Guid.CreateVersion7();
        decimal grossLeft = 100m, feeLeft = 2.26m;

        foreach (decimal share in (decimal[])[33.33m, 33.34m, 33.33m])
        {
            RefundedLine line = PlatformFeeCalculator
                .ForRefund([new RefundableLine(item, 100m, 2.26m, grossLeft, feeLeft, share)], share, "USD")
                .Single();
            grossLeft += line.Gross;
            feeLeft += line.Fee;
        }

        grossLeft.Should().Be(0m);
        feeLeft.Should().Be(0m);
    }

    [Fact]
    public void MoneyTheBankTook_IsBooked_WithoutReturningAFeeTheProviderKept()
    {
        RefundedLine line = PlatformFeeCalculator
            .ForRefund([RefundableLine.Untouched(Guid.CreateVersion7(), 100m, 2.25m)], 100m, "USD", returnsFee: false)
            .Single();

        line.Gross.Should().Be(-100m);
        line.Fee.Should().Be(0m);
    }
}
