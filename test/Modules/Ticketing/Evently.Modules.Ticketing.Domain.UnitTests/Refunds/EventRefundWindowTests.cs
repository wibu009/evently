using Evently.Common.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Events;
using FluentAssertions;

namespace Evently.Modules.Ticketing.Domain.UnitTests.Refunds;

public class EventRefundWindowTests
{
    private static readonly DateTime Now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    private static Event EventAt(DateTime startsAtUtc) =>
        Event.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), "Night", "Description", "Hall", startsAtUtc, null, RefundPolicy.None);

    [Fact]
    public void ALaterDoorTime_FreesNobody()
    {
        Event @event = EventAt(Now.AddDays(30));

        @event.Reschedule(Now.AddDays(30).AddMinutes(90), null, Now);

        @event.RefundWindowUntilUtc.Should().BeNull();
    }

    [Fact]
    public void ManySmallSteps_CountAsOneBigOne()
    {
        Event @event = EventAt(Now.AddDays(30));

        @event.Reschedule(Now.AddDays(30).AddMinutes(90), null, Now);
        @event.Reschedule(Now.AddDays(30).AddMinutes(180), null, Now);

        @event.RescheduledAtUtc.Should().Be(Now);
        @event.RefundWindowUntilUtc.Should().Be(Now + Event.RefundWindow);
    }

    [Fact]
    public void TheWindow_ClosesWhenTheMovedEventStarts()
    {
        Event @event = EventAt(Now.AddDays(30));

        @event.Reschedule(Now.AddDays(3), null, Now);

        @event.RefundWindowUntilUtc.Should().Be(Now.AddDays(3));
    }
}
