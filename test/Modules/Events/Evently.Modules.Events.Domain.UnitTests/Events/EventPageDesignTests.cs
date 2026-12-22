#pragma warning disable CA1054 // Tests pass malformed URL strings intentionally.
using Evently.Common.Domain;
using Evently.Common.Domain.Design;
using Evently.Modules.Events.Domain.Events;
using FluentAssertions;

namespace Evently.Modules.Events.Domain.UnitTests.Events;

public class EventPageDesignTests
{
    [Fact]
    public void Normalize_ShouldAcceptAllExtendedLayoutsAndDualPalettes()
    {
        var design = new EventPageDesign(
            EventPageLayout.Classical,
            EventTypeface.Imperial,
            EventTexture.ArtDeco,
            "#9a6b1e",
            "#faf5e8",
            "#1d1610",
            "Gala opening night",
            "https://images.unsplash.com/photo-1514525253161-7a46d19cd819",
            EventSurfaceStyle.Classic,
            EventCornerStyle.Arch,
            EventOrnamentStyle.Filigree,
            EventHeadlineStyle.Italic,
            "#e5ba64",
            "#120d0a",
            "#f6efe0");

        Result<EventPageDesign> result = design.Normalize();

        result.IsSuccess.Should().BeTrue();
        result.Value.AccentColor.Should().Be("#9A6B1E");
        result.Value.DarkAccentColor.Should().Be("#E5BA64");
        result.Value.DarkBackgroundColor.Should().Be("#120D0A");
    }

    [Theory]
    [InlineData("#FAF5E8", "#E6DFC8")] // Light contrast too low
    [InlineData("#120D0A", "#2C231D")] // Dark contrast too low
    public void Normalize_ShouldRejectLowContrastPalettes(string bg, string fg)
    {
        var design = new EventPageDesign(
            EventPageLayout.Classical,
            EventTypeface.Imperial,
            EventTexture.None,
            "#9A6B1E",
            bg,
            fg,
            null,
            null);

        Result<EventPageDesign> result = design.Normalize();

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Events.UnreadablePalette");
    }

    [Fact]
    public void Normalize_ShouldRejectLowContrastDarkPaletteEvenWhenLightPaletteIsValid()
    {
        var design = new EventPageDesign(
            EventPageLayout.Classical,
            EventTypeface.Imperial,
            EventTexture.None,
            "#9A6B1E",
            "#FAF5E8",
            "#1D1610",
            null,
            null,
            DarkBackgroundColor: "#120D0A",
            DarkForegroundColor: "#2C231D");

        Result<EventPageDesign> result = design.Normalize();

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Events.UnreadablePalette");
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("file:///etc/passwd")]
    [InlineData("https://user:pass@example.com/banner.jpg")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ")]
    [InlineData("https://example.com/banner.jpg\"onerror=\"alert(1)")]
    public void Normalize_ShouldRejectUnsafeOrVideoHeroBannerUrls(string badUrl)
    {
        var design = new EventPageDesign(
            EventPageLayout.Poster,
            EventTypeface.Grotesk,
            EventTexture.Grain,
            null,
            null,
            null,
            null,
            badUrl);

        Result<EventPageDesign> result = design.Normalize();

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(EventErrors.InvalidMediaUrl);
    }

    [Fact]
    public void Normalize_ShouldRejectUndefinedEnumsAndControlChars()
    {
        var badEnum = new EventPageDesign((EventPageLayout)999, EventTypeface.Grotesk, EventTexture.Grain, null, null, null, null, null);
        badEnum.Normalize().Error.Should().Be(EventErrors.InvalidDesign);

        var controlTagline = new EventPageDesign(EventPageLayout.Poster, EventTypeface.Grotesk, EventTexture.Grain, null, null, null, "Bad\nLine", null);
        controlTagline.Normalize().IsFailure.Should().BeTrue();
    }
}
