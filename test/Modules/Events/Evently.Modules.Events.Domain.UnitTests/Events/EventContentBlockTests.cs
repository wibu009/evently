using Evently.Common.Domain;
using Evently.Common.Domain.Design;
using Evently.Modules.Events.Domain.Categories;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.UnitTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Events.Domain.UnitTests.Events;

public class EventContentBlockTests : BaseTest
{
    private static readonly DateTime Now = new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);

    private static Event CreateEvent() => Event.Create(
        Category.Create("Music"),
        Guid.CreateVersion7(),
        "Harbour Lights",
        "An evening by the water",
        "1 Harbour Road",
        Now.AddDays(10),
        null,
        "USD").Value;

    private static EventContentItem Item(
        string title = "The Night Shift",
        string? detail = null,
        string? imageUrl = null,
        string? linkUrl = null) => new(title, null, null, detail, imageUrl, linkUrl);

    private static EventContentBlock Block(
        EventBlockKind kind,
        bool isVisible = true,
        string? heading = null,
        string? body = null,
        params EventContentItem[] items) =>
        new(kind, EventBlockStyle.Auto, EventBlockTone.Plain, isVisible, heading, body, items);

    [Fact]
    public void Blocks_KeepTheirOrder_AndTrimTheirText()
    {
        Event @event = CreateEvent();

        Result result = @event.UpdateContentBlocks(
        [
            Block(EventBlockKind.Venue),
            Block(EventBlockKind.Lineup, heading: "  Tonight  ", items: Item("  Mira Sol  ", "First line\r\nSecond line")),
            Block(EventBlockKind.About)
        ]);

        result.IsSuccess.Should().BeTrue();
        @event.ContentBlocks.Select(b => b.Kind).Should().Equal(EventBlockKind.Venue, EventBlockKind.Lineup, EventBlockKind.About);
        EventContentBlock lineup = @event.ContentBlocks.ElementAt(1);
        lineup.Heading.Should().Be("Tonight");
        lineup.Items.Single().Title.Should().Be("Mira Sol");
        lineup.Items.Single().Detail.Should().Be("First line\nSecond line");
        @event.DomainEvents.Should().ContainSingle("only the creation of the event concerns other modules");
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html;base64,PHNjcmlwdD4=")]
    [InlineData("http://sponsor.example")]
    [InlineData("https://user:secret@sponsor.example")]
    [InlineData("//sponsor.example")]
    [InlineData("https://sponsor.example/\"onclick=\"x")]
    public void Links_MustBePlainHttps(string address)
    {
        Event @event = CreateEvent();

        @event.UpdateContentBlocks([Block(EventBlockKind.Sponsors, items: Item(linkUrl: address))])
            .Error.Should().Be(EventContentErrors.InvalidLink);
        @event.ContentBlocks.Should().BeEmpty();
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ")]
    public void Images_MustBeImages(string address)
    {
        CreateEvent().UpdateContentBlocks([Block(EventBlockKind.Speakers, items: Item(imageUrl: address))])
            .Error.Should().Be(PageDesignErrors.InvalidMediaUrl);
    }

    [Theory]
    [InlineData(EventBlockKind.About)]
    [InlineData(EventBlockKind.Venue)]
    public void DescriptionAndVenue_CannotBeHidden(EventBlockKind kind)
    {
        CreateEvent().UpdateContentBlocks([Block(kind, isVisible: false)])
            .Error.Should().Be(EventContentErrors.RequiredBlockHidden);
    }

    [Theory]
    [InlineData(EventBlockKind.About)]
    [InlineData(EventBlockKind.Venue)]
    [InlineData(EventBlockKind.Countdown)]
    public void UniqueBlocks_AppearOnce(EventBlockKind kind)
    {
        CreateEvent().UpdateContentBlocks([Block(kind), Block(kind)])
            .Error.Should().Be(EventContentErrors.DuplicateBlock);
    }

    [Fact]
    public void Limits_AreEnforced()
    {
        Event @event = CreateEvent();
        EventContentItem[] tooMany = [.. Enumerable.Range(0, EventContentBlock.MaxItems + 1).Select(i => Item($"Act {i}"))];
        EventContentBlock[] tooManyBlocks = [.. Enumerable.Range(0, Event.MaxContentBlocks + 1).Select(_ => Block(EventBlockKind.Text))];

        @event.UpdateContentBlocks([Block(EventBlockKind.Lineup, items: tooMany)]).Error.Should().Be(EventContentErrors.InvalidBlock);
        @event.UpdateContentBlocks(tooManyBlocks).Error.Should().Be(EventContentErrors.TooManyBlocks(Event.MaxContentBlocks));
        @event.UpdateContentBlocks([Block((EventBlockKind)99)]).Error.Should().Be(EventContentErrors.InvalidBlock);
        @event.UpdateContentBlocks([Block(EventBlockKind.Text, items: Item())]).Error.Should().Be(EventContentErrors.InvalidBlock);
        @event.UpdateContentBlocks([Block(EventBlockKind.Text, body: new string('x', EventContentBlock.MaxBodyLength + 1))])
            .Error.Should().Be(EventContentErrors.InvalidBlock);
        @event.UpdateContentBlocks([Block(EventBlockKind.Faq, items: Item("   "))]).Error.Should().Be(EventContentErrors.InvalidItem);
        @event.UpdateContentBlocks([Block(EventBlockKind.Faq, items: Item("Bell\u0007"))]).Error.Should().Be(EventContentErrors.InvalidItem);
        @event.UpdateContentBlocks([Block(EventBlockKind.Faq, items: Item(detail: new string('x', EventContentItem.MaxDetailLength + 1)))])
            .Error.Should().Be(EventContentErrors.InvalidItem);
    }

    [Fact]
    public void Blocks_AreFrozen_UnderLegalHold()
    {
        Event @event = CreateEvent();
        @event.Publish(Now).IsSuccess.Should().BeTrue();
        @event.Takedown(Guid.CreateVersion7(), "FRAUD", "Removed.", null, Now).IsSuccess.Should().BeTrue();

        @event.UpdateContentBlocks([]).Error.Should().Be(EventErrors.UnderLegalHold);
    }

    [Fact]
    public void Screening_ReadsHiddenBlocks_AndTheirLinks()
    {
        Event withText = CreateEvent();
        withText.UpdateContentBlocks([Block(EventBlockKind.Faq, isVisible: false, items: Item("How?", "A guaranteed crypto return"))])
            .IsSuccess.Should().BeTrue();
        Event withLink = CreateEvent();
        withLink.UpdateContentBlocks([Block(EventBlockKind.Sponsors, items: Item(linkUrl: "https://bit.ly/abc"))])
            .IsSuccess.Should().BeTrue();

        EventContentScreener.Screen(withText, true, 10m).Severity.Should().Be(ScreeningSeverity.Blocked);
        EventContentScreener.Screen(withLink, true, 10m).Severity.Should().Be(ScreeningSeverity.Blocked);
        EventContentScreener.Screen(CreateEvent(), true, 10m).Severity.Should().Be(ScreeningSeverity.Clean);
    }
}
