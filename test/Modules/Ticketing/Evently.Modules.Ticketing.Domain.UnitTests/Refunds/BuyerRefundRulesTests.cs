using Evently.Common.Domain;
using Evently.Common.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Refunds;
using FluentAssertions;

namespace Evently.Modules.Ticketing.Domain.UnitTests.Refunds;

public class BuyerRefundRulesTests
{
    private static readonly DateTime Now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    private static BuyerRefundContext Ticket(RefundPolicy policy, double startsInDays, decimal amount = 20m) => new(
        amount,
        Used: false,
        Transferred: false,
        OrderedAtUtc: Now.AddDays(-10),
        policy,
        EventStartsAtUtc: Now.AddDays(startsInDays),
        EventEndsAtUtc: null,
        RescheduledAtUtc: null,
        RefundWindowUntilUtc: null);

    [Theory]
    [InlineData(RefundPolicy.ThirtyDays, 30.1, BuyerRefundDecision.Automatic)]
    [InlineData(RefundPolicy.ThirtyDays, 29.9, BuyerRefundDecision.OnRequest)]
    [InlineData(RefundPolicy.SevenDays, 7.1, BuyerRefundDecision.Automatic)]
    [InlineData(RefundPolicy.SevenDays, 6.9, BuyerRefundDecision.OnRequest)]
    [InlineData(RefundPolicy.OneDay, 1.1, BuyerRefundDecision.Automatic)]
    [InlineData(RefundPolicy.OneDay, 0.9, BuyerRefundDecision.OnRequest)]
    [InlineData(RefundPolicy.OnRequest, 300, BuyerRefundDecision.OnRequest)]
    [InlineData(RefundPolicy.None, 300, BuyerRefundDecision.No)]
    [InlineData(RefundPolicy.OneDay, -13.9, BuyerRefundDecision.OnRequest)]
    [InlineData(RefundPolicy.OneDay, -14.1, BuyerRefundDecision.No)]
    public void ThePolicy_Decides_WhenSomebodyChangesTheirMind(RefundPolicy policy, double startsInDays, BuyerRefundDecision expected)
    {
        BuyerRefundRules.Decide(Ticket(policy, startsInDays), Now).Decision.Should().Be(expected);
    }

    [Fact]
    public void AUsedOrPassedOnTicket_NeverComesBackOnItsOwn()
    {
        BuyerRefundContext ticket = Ticket(RefundPolicy.OneDay, 30);

        BuyerRefundRules.Decide(ticket with { Used = true }, Now).Should().Be((BuyerRefundDecision.No, OrderRefundErrors.TicketUsed));
        BuyerRefundRules.Decide(ticket with { Transferred = true }, Now).Should().Be((BuyerRefundDecision.No, OrderRefundErrors.TicketTransferred));
    }

    [Fact]
    public void AFreeTicket_CanBeGivenBack_UntilTheEventStarts_WhateverThePolicy()
    {
        BuyerRefundRules.Decide(Ticket(RefundPolicy.None, 0.01, amount: 0m), Now).Decision.Should().Be(BuyerRefundDecision.Automatic);
        BuyerRefundRules.Decide(Ticket(RefundPolicy.OneDay, -0.01, amount: 0m), Now).Should().Be((BuyerRefundDecision.No, OrderRefundErrors.TooLate));
    }

    [Fact]
    public void AMovedEvent_FreesThoseWhoBoughtTheOldDate_EvenWithoutRefunds()
    {
        BuyerRefundContext moved = Ticket(RefundPolicy.None, 60) with { RescheduledAtUtc = Now.AddDays(-1), RefundWindowUntilUtc = Now.AddDays(13) };

        BuyerRefundRules.Decide(moved, Now).Decision.Should().Be(BuyerRefundDecision.Automatic);
        BuyerRefundRules.AutomaticUntilUtc(moved, Now).Should().Be(Now.AddDays(13));

        // Bought when the new date was already known, or thought about it for too long.
        BuyerRefundRules.Decide(moved with { OrderedAtUtc = Now.AddHours(-1) }, Now).Decision.Should().Be(BuyerRefundDecision.No);
        BuyerRefundRules.Decide(moved, Now.AddDays(14)).Decision.Should().Be(BuyerRefundDecision.No);
    }

    [Fact]
    public void ALongEvent_CanBeAskedAbout_FromItsEnd_NotItsStart()
    {
        BuyerRefundContext festival = Ticket(RefundPolicy.SevenDays, -16) with { EventEndsAtUtc = Now.AddDays(-13) };

        BuyerRefundRules.Decide(festival, Now).Decision.Should().Be(BuyerRefundDecision.OnRequest);
    }
}
