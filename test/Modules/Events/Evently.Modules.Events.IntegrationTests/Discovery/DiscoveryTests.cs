using Evently.Common.Domain;
using Evently.Modules.Events.Application.Console.ChangeOrganizationStatus;
using Evently.Modules.Events.Application.Discovery;
using Evently.Modules.Events.Application.Discovery.BrowseEvents;
using Evently.Modules.Events.Application.Discovery.GetDiscovery;
using Evently.Modules.Events.Application.Discovery.GetOrganizer;
using Evently.Modules.Events.Application.Discovery.RecordEventSales;
using Evently.Modules.Events.Application.Events.PublishEvent;
using Evently.Modules.Events.Application.TicketTypes.CreateTicketType;
using Evently.Modules.Events.Application.TicketTypes.UpdateTicketTypeDetails;
using Evently.Modules.Events.IntegrationTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Events.IntegrationTests.Discovery;

public class DiscoveryTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private async Task<(Guid EventId, Guid TierId)> PublishedEventAsync(Guid organizationId, DateTime startsAtUtc, decimal price = 30m, decimal quantity = 50m)
    {
        Guid categoryId = await Sender.CreateCategoryAsync(Faker.Music.Genre());
        Guid eventId = await Sender.CreateEventAsync(categoryId, startsAtUtc, organizationId);
        Result<Guid> tier = await Sender.Send(new CreateTicketTypeCommand(CommandHelpers.ActorId, eventId, "GA", price, "USD", quantity));
        (await Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, eventId, CommandHelpers.Attestation))).IsSuccess.Should().BeTrue();

        return (eventId, tier.Value);
    }

    // The discovery rails are cached for a minute; a unique offset gives each test its own cache entry.
    private static int UniqueOffset() => System.Security.Cryptography.RandomNumberGenerator.GetInt32(-800, 800);

    [Fact]
    public async Task Browse_PagesWithACursor_WithoutRepeats_AndHidesDrafts()
    {
        await CleanDatabaseAsync();
        Guid orgId = await Sender.CreateOrganizationAsync();
        await Sender.Send(new ChangeOrganizationStatusCommand(Guid.CreateVersion7(), orgId, OrganizationStatusAction.Verify, null));
        for (int i = 1; i <= 5; i++)
        {
            await PublishedEventAsync(orgId, DateTime.UtcNow.AddDays(i));
        }

        Guid draftCategory = await Sender.CreateCategoryAsync("Draft only");
        Guid draft = await Sender.CreateEventAsync(draftCategory, DateTime.UtcNow.AddDays(2), orgId);

        var seen = new List<EventCardResponse>();
        string? cursor = null;
        int pages = 0;
        do
        {
            Result<BrowseEventsPage> page = await Sender.Send(new BrowseEventsQuery(null, null, null, null, null, false, BrowseSort.Soonest, cursor, 2));
            seen.AddRange(page.Value.Items);
            cursor = page.Value.NextCursor;
            pages++;
        }
        while (cursor is not null && pages < 10);

        seen.Should().HaveCount(5);
        seen.Select(e => e.Id).Should().OnlyHaveUniqueItems().And.NotContain(draft);
        seen.Should().BeInAscendingOrder(e => e.StartAtUtc);
        pages.Should().Be(3);
    }

    [Fact]
    public async Task HotRail_RanksBySalesThisWeek_AndDealsRail_ShowsDiscountedTiers()
    {
        Guid orgId = await Sender.CreateOrganizationAsync();
        await Sender.Send(new ChangeOrganizationStatusCommand(Guid.CreateVersion7(), orgId, OrganizationStatusAction.Verify, null));
        (Guid hot, _) = await PublishedEventAsync(orgId, DateTime.UtcNow.AddDays(3), quantity: 100m);
        (Guid deal, Guid dealTier) = await PublishedEventAsync(orgId, DateTime.UtcNow.AddDays(4), price: 20m);

        await Sender.Send(new RecordEventSalesCommand(hot, DateOnly.FromDateTime(DateTime.UtcNow), 75m));
        await Sender.Send(new UpdateTicketTypeDetailsCommand(CommandHelpers.ActorId, dealTier, null, null, 35m, 10, []));

        Result<DiscoveryResponse> discovery = await Sender.Send(new GetDiscoveryQuery(UniqueOffset()));

        DiscoveryRail hotRail = discovery.Value.Rails.Single(r => r.Key == "hot");
        hotRail.Events.Should().Contain(e => e.Id == hot && e.TicketsSoldThisWeek == 75m);
        DiscoveryRail fast = discovery.Value.Rails.Single(r => r.Key == "selling-fast");
        fast.Events.Should().Contain(e => e.Id == hot && e.SellingFast);
        DiscoveryRail deals = discovery.Value.Rails.Single(r => r.Key == "deals");
        deals.Events.Should().Contain(e => e.Id == deal && e.CompareAtPrice == 35m && e.FromPrice == 20m);
    }

    [Fact]
    public async Task Card_OnlyStrikesThrough_ThePriceOfTheTierItAdvertises()
    {
        // Regression: a full-price cheap tier was shown as "from 18, was 36" because a pricier tier had a sale.
        Guid orgId = await Sender.CreateOrganizationAsync();
        (Guid eventId, _) = await PublishedEventAsync(orgId, DateTime.UtcNow.AddDays(5), price: 18m);
        Result<Guid> weekend = await Sender.Send(new CreateTicketTypeCommand(CommandHelpers.ActorId, eventId, "Weekend", 28m, "USD", 30m));
        await Sender.Send(new UpdateTicketTypeDetailsCommand(CommandHelpers.ActorId, weekend.Value, null, null, 36m, 10, []));

        Result<BrowseEventsPage> page = await Sender.Send(new BrowseEventsQuery(null, null, null, null, null, false, BrowseSort.Soonest, null, 60));

        EventCardResponse card = page.Value.Items.Single(e => e.Id == eventId);
        card.FromPrice.Should().Be(18m);
        card.CompareAtPrice.Should().BeNull();
    }

    [Fact]
    public async Task SuspendedOrganizers_DisappearFromDiscovery()
    {
        Guid orgId = await Sender.CreateOrganizationAsync();
        (Guid eventId, _) = await PublishedEventAsync(orgId, DateTime.UtcNow.AddDays(2));

        await Sender.Send(new ChangeOrganizationStatusCommand(Guid.CreateVersion7(), orgId, OrganizationStatusAction.Suspend, "Fraud"));

        Result<BrowseEventsPage> page = await Sender.Send(new BrowseEventsQuery(null, null, null, null, null, false, BrowseSort.Soonest, null, 60));
        page.Value.Items.Should().NotContain(e => e.Id == eventId);
    }

    [Fact]
    public async Task OrganizerPage_ShowsTheProfile_AndTheirEventsAreFilterable()
    {
        Guid orgId = await Sender.CreateOrganizationAsync();
        (Guid eventId, _) = await PublishedEventAsync(orgId, DateTime.UtcNow.AddDays(2));
        Result<BrowseEventsPage> any = await Sender.Send(new BrowseEventsQuery(null, null, null, null, null, false, BrowseSort.Newest, null, 60));
        string slug = any.Value.Items.Single(e => e.Id == eventId).OrganizerSlug;

        Result<OrganizerResponse> organizer = await Sender.Send(new GetOrganizerQuery(slug));
        Result<BrowseEventsPage> theirs = await Sender.Send(new BrowseEventsQuery(null, null, slug, null, null, false, BrowseSort.Soonest, null));

        organizer.Value.UpcomingEvents.Should().Be(1);
        theirs.Value.Items.Should().ContainSingle(e => e.Id == eventId);
    }

    [Theory]
    [InlineData("2026-11-25T10:00:00Z", 0, "2026-11-27T18:00:00Z")] // Wednesday -> coming Friday
    [InlineData("2026-11-28T20:00:00Z", 0, "2026-11-27T18:00:00Z")] // Saturday -> the current weekend
    [InlineData("2026-11-27T20:00:00Z", 420, "2026-11-27T11:00:00Z")] // UTC+7: Saturday 03:00 local
    public void Weekend_IsTheViewersFridayEveningToSunday(string now, int offset, string expectedFrom)
    {
        (DateTime from, DateTime to) = DiscoveryCalendar.Weekend(DateTime.Parse(now, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal), offset);

        from.Should().Be(DateTime.Parse(expectedFrom, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal));
        (to - from).Should().Be(TimeSpan.FromHours(54));
    }
}
