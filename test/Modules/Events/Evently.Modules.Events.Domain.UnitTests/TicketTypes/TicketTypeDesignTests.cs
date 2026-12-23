using Evently.Common.Domain;
using Evently.Modules.Events.Domain.Categories;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.TicketTypes;
using FluentAssertions;

#pragma warning disable CA1054 // Tests supply invalid URL strings to verify domain rejection.

namespace Evently.Modules.Events.Domain.UnitTests.TicketTypes;

public class TicketTypeDesignTests
{
    private static TicketType CreateSampleTicketType()
    {
        var category = Category.Create("Concerts");
        Event @event = Event.Create(
            category,
            Guid.NewGuid(),
            "Sample Night",
            "Live show",
            "Berlin",
            DateTime.UtcNow.AddDays(5),
            null,
            "USD").Value;

        return TicketType.Create(@event, "GA", 25m, 100m).Value;
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:image/svg+xml,<svg onload=alert(1)></svg>")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ")]
    [InlineData("https://user:pass@cdn.example.com/bg.png")]
    [InlineData("https://cdn.example.com/bg.png\"onerror=alert(1)")]
    [InlineData("https://cdn.example.com/bg.png\r\nX-Injected: 1")]
    public void UpdateDesign_ShouldRejectUnsafeBackgroundImageUrls(string badUrl)
    {
        TicketType tier = CreateSampleTicketType();

        Result result = tier.UpdateDesign("#FF5A36", badUrl);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(TicketTypeErrors.InvalidBackgroundImageUrl);
    }

    [Fact]
    public void UpdateDesign_ShouldNormalizeValidColorAndImageUrl()
    {
        TicketType tier = CreateSampleTicketType();

        Result result = tier.UpdateDesign(" #ff5a36 ", "https://cdn.example.com/ticket-bg.webp");

        result.IsSuccess.Should().BeTrue();
        tier.Color.Should().Be("#FF5A36");
        tier.BackgroundImageUrl.Should().Be("https://cdn.example.com/ticket-bg.webp");
    }
}
