using Evently.Common.Domain;
using Evently.Modules.Events.Domain.Categories;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.Moderation;
using Evently.Modules.Events.Domain.UnitTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Events.Domain.UnitTests.Events;

public class EventSafeHarborTests : BaseTest
{
    private static readonly DateTime Now = new(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);

    private static Event CreatePublishedEvent(string title = "Indie Showcase", string description = "Live music downtown")
    {
        var category = Category.Create("Music");
        Event @event = Event.Create(
            category,
            Guid.CreateVersion7(),
            title,
            description,
            "123 Main St",
            Now.AddDays(10),
            Now.AddDays(11)).Value;

        @event.Publish(Now).IsSuccess.Should().BeTrue();
        @event.ClearDomainEvents();
        return @event;
    }

    [Fact]
    public void Takedown_ShouldSetLegalHold_AndBlockAllEventMutations()
    {
        Event @event = CreatePublishedEvent();
        var imageId = Guid.CreateVersion7();
        var design = new EventPageDesign(EventPageLayout.Poster, EventTypeface.Grotesk, EventTexture.Grain, "#111111", null, null, null, null);

        Result takedown = @event.Takedown(Guid.CreateVersion7(), "COPYRIGHT", "Removed under DMCA notice.", "DMCA-2026-01", Now.AddHours(1));
        takedown.IsSuccess.Should().BeTrue();
        @event.Status.Should().Be(EventStatus.TakenDown);
        @event.LegalHold.Should().BeTrue();
        @event.TakedownReasonCode.Should().Be("COPYRIGHT");
        AssertDomainEventWasPublished<EventTakenDownDomainEvent>(@event);

        @event.Publish(Now.AddHours(2)).Error.Should().Be(EventErrors.UnderLegalHold);
        @event.Cancel(Now.AddHours(2)).Error.Should().Be(EventErrors.UnderLegalHold);
        @event.Complete(Now.AddDays(12)).Error.Should().Be(EventErrors.UnderLegalHold);
        @event.Reschedule(Now.AddDays(15), Now.AddDays(16)).Error.Should().Be(EventErrors.UnderLegalHold);
        @event.UpdateDetails("New", "New desc", "Loc").Error.Should().Be(EventErrors.UnderLegalHold);
        @event.UpdateVenue("Venue", null, null, null).Error.Should().Be(EventErrors.UnderLegalHold);
        @event.UpdateAppearance(design).Error.Should().Be(EventErrors.UnderLegalHold);
        @event.AddMedia("https://cdn.evently.test/a.jpg", EventMediaKind.Image, "poster", Now.AddHours(2)).Error.Should().Be(EventErrors.UnderLegalHold);
        @event.RemoveImage(imageId).Error.Should().Be(EventErrors.UnderLegalHold);
        @event.SetCoverImage(imageId).Error.Should().Be(EventErrors.UnderLegalHold);
        @event.Takedown(Guid.CreateVersion7(), "FRAUD", "Again", null, Now.AddHours(3)).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void ContentScreener_ShouldBlockProhibitedPhrasesAndShorteners_AndFlagHighRiskListings()
    {
        Event clean = CreatePublishedEvent();
        EventContentScreener.Screen(clean, isOrganizationVerified: true, maxTicketPrice: 100m).Severity
            .Should().Be(ScreeningSeverity.Clean);

        Event scam = CreatePublishedEvent("Guaranteed Crypto Return Seminar", "Double your money");
        EventContentScreener.Screen(scam, isOrganizationVerified: true, maxTicketPrice: 50m).Severity
            .Should().Be(ScreeningSeverity.Blocked);

        Event shortener = CreatePublishedEvent();
        shortener.UpdateVenue("Hall A", null, null, "https://bit.ly/fake-map").IsSuccess.Should().BeTrue();
        EventContentScreener.Screen(shortener, isOrganizationVerified: true, maxTicketPrice: 50m).Severity
            .Should().Be(ScreeningSeverity.Blocked);

        Event highValueUnverified = CreatePublishedEvent();
        EventContentScreener.Screen(highValueUnverified, isOrganizationVerified: false, maxTicketPrice: 5000m).Severity
            .Should().Be(ScreeningSeverity.Flagged);
    }

    [Fact]
    public void AttestationPolicy_And_BlockedIdentity_ShouldProduceDeterministicHashes()
    {
        EventPublishAttestationPolicy.Clauses.Should().NotBeEmpty();
        EventPublishAttestationPolicy.TextSha256.Should().HaveLength(64);

        string h1 = BlockedIdentity.ComputeHash(BlockedIdentityKind.BillingEmail, "  Fraud@Example.COM ");
        string h2 = BlockedIdentity.ComputeHash(BlockedIdentityKind.BillingEmail, "fraud@example.com");
        h1.Should().Be(h2);

        var blocked = BlockedIdentity.Create(
            BlockedIdentityKind.TaxId,
            "079123456789",
            Guid.CreateVersion7(),
            "Repeated fraud",
            Guid.CreateVersion7(),
            Now);

        blocked.IsActive.Should().BeTrue();
        blocked.MaskedHint.Should().Be("07***89");
        blocked.Deactivate();
        blocked.IsActive.Should().BeFalse();
    }
}
