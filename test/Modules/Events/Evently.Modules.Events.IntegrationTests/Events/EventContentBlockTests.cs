using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Events.GetEvent;
using Evently.Modules.Events.Application.Events.GetManagedEvent;
using Evently.Modules.Events.Application.Events.PublishEvent;
using Evently.Modules.Events.Application.Events.UpdateEventContentBlocks;
using Evently.Modules.Events.Application.TicketTypes.CreateTicketType;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.Organizations;
using Evently.Modules.Events.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Events.IntegrationTests.Events;

public class EventContentBlockTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static EventContentItemInput Item(string title, string? detail = null) => new(title, null, "19:00", detail, null, null);

    private static EventContentBlockInput Block(EventBlockKind kind, bool isVisible, params EventContentItemInput[] items) =>
        new(kind, EventBlockStyle.Showcase, EventBlockTone.Inverted, isVisible, "Custom heading", null, items);

    private static UpdateEventContentBlocksCommand Command(Guid eventId, Guid? actorId = null, params EventContentBlockInput[] blocks) =>
        new(actorId ?? CommandHelpers.ActorId, eventId, blocks);

    private async Task<Guid> CreateDraftAsync(Guid? organizationId = null)
    {
        await CleanDatabaseAsync();
        Guid orgId = organizationId ?? await Sender.CreateOrganizationAsync();
        Guid categoryId = await Sender.CreateCategoryAsync(Faker.Music.Genre());
        return await Sender.CreateEventAsync(categoryId, DateTime.UtcNow.AddDays(10), orgId);
    }

    private async Task PublishAsync(Guid eventId)
    {
        (await Sender.Send(new CreateTicketTypeCommand(CommandHelpers.ActorId, eventId, "GA", 20m, "USD", 50m))).IsSuccess.Should().BeTrue();
        (await Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, eventId, CommandHelpers.Attestation))).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Blocks_RoundTrip_InOrder_AndReplaceThePreviousOnes()
    {
        Guid eventId = await CreateDraftAsync();

        (await Sender.Send(new GetManagedEventQuery(CommandHelpers.ActorId, eventId))).Value.ContentBlocks.Should().BeEmpty();

        (await Sender.Send(Command(eventId, null, Block(EventBlockKind.Faq, true, Item("Old"))))).IsSuccess.Should().BeTrue();
        (await Sender.Send(Command(
            eventId,
            null,
            Block(EventBlockKind.Venue, true),
            Block(EventBlockKind.Lineup, true, Item("Mira Sol", "Headliner"), Item("The Night Shift")),
            Block(EventBlockKind.About, true)))).IsSuccess.Should().BeTrue();

        Result<EventResponse> read = await Sender.Send(new GetManagedEventQuery(CommandHelpers.ActorId, eventId));

        read.Value.ContentBlocks.Select(b => b.Kind).Should().Equal("Venue", "Lineup", "About");
        EventContentBlockResponse lineup = read.Value.ContentBlocks[1];
        lineup.Should().BeEquivalentTo(new { Style = "Showcase", Tone = "Inverted", IsVisible = true, Heading = "Custom heading" });
        lineup.Items.Select(i => i.Title).Should().Equal("Mira Sol", "The Night Shift");
        lineup.Items[0].Should().Be(new EventContentItemResponse("Mira Sol", null, "19:00", "Headliner", null, null));
    }

    [Fact]
    public async Task HiddenBlocks_ReachTheOrganizer_ButNeverThePublic()
    {
        Guid eventId = await CreateDraftAsync();
        (await Sender.Send(Command(
            eventId,
            null,
            Block(EventBlockKind.Lineup, false, Item("Secret guest")),
            Block(EventBlockKind.Faq, true, Item("When do doors open?", "At six"))))).IsSuccess.Should().BeTrue();
        await PublishAsync(eventId);

        EventResponse managed = (await Sender.Send(new GetManagedEventQuery(CommandHelpers.ActorId, eventId))).Value;
        EventResponse published = (await Sender.Send(new GetEventQuery(eventId, PublicOnly: true))).Value;

        managed.ContentBlocks.Should().HaveCount(2);
        published.ContentBlocks.Should().ContainSingle().Which.Kind.Should().Be("Faq");
    }

    [Fact]
    public async Task OnlyMembersWhoManageEvents_CanChangeTheBlocks()
    {
        await CleanDatabaseAsync();
        Guid organizationId = await Sender.CreateOrganizationAsync();
        var doorStaff = Guid.CreateVersion7();
        await Sender.AddMemberReplicaAsync(organizationId, doorStaff, OrganizationRole.DoorStaff);
        Guid categoryId = await Sender.CreateCategoryAsync(Faker.Music.Genre());
        Guid eventId = await Sender.CreateEventAsync(categoryId, DateTime.UtcNow.AddDays(10), organizationId);

        Result stranger = await Sender.Send(Command(eventId, Guid.CreateVersion7(), Block(EventBlockKind.About, true)));
        Result staff = await Sender.Send(Command(eventId, doorStaff, Block(EventBlockKind.About, true)));
        Result missing = await Sender.Send(Command(Guid.CreateVersion7(), null, Block(EventBlockKind.About, true)));

        stranger.Error.Should().Be(OrganizationErrors.AccessDenied);
        staff.IsFailure.Should().BeTrue();
        missing.Error.Should().Be(stranger.Error, "a foreign event answers exactly like a missing one");
        (await Sender.Send(new GetEventQuery(eventId))).Value.ContentBlocks.Should().BeEmpty();
    }

    [Fact]
    public async Task ALivePage_IsScreenedAgain_AndKeepsARevision()
    {
        Guid eventId = await CreateDraftAsync();
        await PublishAsync(eventId);

        Result blocked = await Sender.Send(Command(eventId, null, Block(EventBlockKind.Faq, true, Item("Why?", "A guaranteed crypto return"))));
        Result flagged = await Sender.Send(Command(eventId, null, Block(EventBlockKind.Faq, true, Item("Why?", "Our crypto airdrop"))));

        blocked.Error.Should().Be(EventContentErrors.Prohibited);
        flagged.IsSuccess.Should().BeTrue();

        Event stored = await DbContext.Set<Event>().AsNoTracking().SingleAsync(e => e.Id == eventId);
        stored.FlaggedForReview.Should().BeTrue();
        List<EventRevision> revisions = await DbContext.Set<EventRevision>().AsNoTracking()
            .Where(r => r.EventId == eventId).OrderBy(r => r.RevisionNumber).ToListAsync();
        revisions.Select(r => r.Action).Should().Equal("Published", "UpdatedContent");
        revisions[1].SnapshotJson.Should().Contain("Our crypto airdrop");
    }

    [Fact]
    public async Task OversizedInput_IsRejected_ByTheValidator()
    {
        Guid eventId = await CreateDraftAsync();
        EventContentItemInput[] items = [.. Enumerable.Range(0, EventContentBlock.MaxItems + 1).Select(i => Item($"Act {i}"))];

        Result tooMany = await Sender.Send(Command(eventId, null, Block(EventBlockKind.Lineup, true, items)));
        Result tooLong = await Sender.Send(Command(eventId, null, Block(EventBlockKind.Lineup, true, Item(new string('x', 200)))));

        tooMany.Error.Type.Should().Be(ErrorType.Validation);
        tooLong.Error.Type.Should().Be(ErrorType.Validation);
    }
}
