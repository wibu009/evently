using Evently.Common.Domain;
using Evently.Common.Domain.Refunds;
using Evently.Modules.Events.Domain.Categories;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.UnitTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Events.Domain.UnitTests.Events;

public class EventRefundPolicyTests : BaseTest
{
    private static readonly DateTime Now = new(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc);

    private static Event Draft() => Event.Create(
        Category.Create("Music"), Guid.CreateVersion7(), "Harbour Lights", "An evening", "1 Harbour Road", Now.AddDays(40), null, "USD").Value;

    [Fact]
    public void ADraft_MayTakeAnyPolicy_WithoutTellingAnyone()
    {
        Event draft = Draft();
        draft.RefundPolicy.Should().Be(RefundPolicies.Default);

        draft.ChangeRefundPolicy(RefundPolicy.OneDay).IsSuccess.Should().BeTrue();
        draft.ChangeRefundPolicy(RefundPolicy.None).IsSuccess.Should().BeTrue();

        draft.RefundPolicy.Should().Be(RefundPolicy.None);
        draft.DomainEvents.OfType<EventRefundPolicyChangedDomainEvent>().Should().BeEmpty();
    }

    [Fact]
    public void APublishedEvent_CanOnlyBecomeMoreGenerous()
    {
        Event published = Draft();
        published.Publish(Now);

        published.ChangeRefundPolicy(RefundPolicy.ThirtyDays).Error.Should().Be(EventErrors.RefundPolicyLocked);
        published.RefundPolicy.Should().Be(RefundPolicy.SevenDays);

        published.ChangeRefundPolicy(RefundPolicy.OneDay).IsSuccess.Should().BeTrue();
        AssertDomainEventWasPublished<EventRefundPolicyChangedDomainEvent>(published).RefundPolicy.Should().Be(RefundPolicy.OneDay);
    }

    [Fact]
    public void ACanceledEvent_KeepsItsPolicy()
    {
        Event canceled = Draft();
        canceled.Publish(Now);
        canceled.Cancel(Now);

        Result changed = canceled.ChangeRefundPolicy(RefundPolicy.OneDay);

        changed.Error.Should().Be(EventErrors.CannotUpdate);
    }

    [Theory]
    [InlineData(RefundPolicy.None, null)]
    [InlineData(RefundPolicy.OnRequest, null)]
    [InlineData(RefundPolicy.ThirtyDays, 30)]
    [InlineData(RefundPolicy.SevenDays, 7)]
    [InlineData(RefundPolicy.OneDay, 1)]
    public void ThePolicy_SaysUntilWhenARefundIsAutomatic(RefundPolicy policy, int? daysBefore) =>
        policy.AutomaticUntilUtc(Now).Should().Be(daysBefore is { } days ? Now.AddDays(-days) : null);
}
