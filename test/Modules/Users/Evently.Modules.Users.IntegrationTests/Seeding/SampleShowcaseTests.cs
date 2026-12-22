using Evently.Api.Seeding;
using Evently.Common.Domain;
using Evently.Common.Domain.Design;
using Evently.Modules.Events.Application.Events.UpdateEventContentBlocks;
using Evently.Modules.Events.Domain.Events;
using FluentAssertions;

namespace Evently.Modules.Users.IntegrationTests.Seeding;

/// <summary>The seeder only logs a rejected design, so a typo in the showcase would silently give a page without its look.</summary>
public sealed class SampleShowcaseTests
{
    private static readonly SampleCatalog.Organization[] Organizations = SampleShowcase.Organizations;

    private static readonly SampleCatalog.Event[] Events = [.. Organizations.SelectMany(o => o.Events)];

    [Fact]
    public void Showcase_HasDozensOfPages_AndNoTwoEventsShareADesign()
    {
        Events.Should().HaveCountGreaterThanOrEqualTo(36);
        Events.Select(e => (e.Look.Layout, e.Look.Typeface, e.Look.Texture, e.Look.SurfaceStyle, e.Look.CornerStyle, e.Look.OrnamentStyle, e.Look.HeadlineStyle))
            .Should().OnlyHaveUniqueItems();
        Organizations.Select(o => (o.Look!.Page.Layout, o.Look.Page.Typeface, o.Look.Page.Texture)).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void Showcase_UsesEveryDesignOption()
    {
        Events.Select(e => e.Look.Layout).Should().Contain(Enum.GetValues<EventPageLayout>());
        Events.Select(e => e.Look.Typeface).Should().Contain(Enum.GetValues<EventTypeface>());
        Events.Select(e => e.Look.Texture).Should().Contain(Enum.GetValues<EventTexture>());
        Events.Select(e => e.Look.SurfaceStyle).Should().Contain(Enum.GetValues<EventSurfaceStyle>());
        Events.SelectMany(e => e.Sections!).Select(s => s.Kind).Should().Contain(Enum.GetValues<EventBlockKind>());
    }

    [Fact]
    public void EveryPage_PassesTheDomainRules()
    {
        IEnumerable<SampleCatalog.Look> looks = Organizations.Select(o => o.Look!.Page).Concat(Events.Select(e => e.Look));

        foreach (SampleCatalog.Look look in looks)
        {
            Result<EventPageDesign> design = new EventPageDesign(
                look.Layout, look.Typeface, look.Texture, look.Accent, look.Background, look.Foreground, look.Tagline, HeroBannerUrl: null,
                look.SurfaceStyle, look.CornerStyle, look.OrnamentStyle, look.HeadlineStyle,
                look.DarkAccent, look.DarkBackground, look.DarkForeground).Normalize();

            design.IsSuccess.Should().BeTrue("{0} must be valid", look.Tagline);
        }
    }

    [Fact]
    public void EveryPage_ShowsTheDescriptionAndTheVenueOnce_AndStaysWithinTheLimits()
    {
        foreach (SampleCatalog.Event sample in Events)
        {
            EventContentBlockInput[] sections = sample.Sections!;

            sections.Count(s => s.Kind == EventBlockKind.About).Should().Be(1, sample.Title);
            sections.Count(s => s.Kind == EventBlockKind.Venue).Should().Be(1, sample.Title);
            sections.Length.Should().BeLessThanOrEqualTo(Event.MaxContentBlocks);
            SampleCatalog.Categories.Should().Contain(sample.Category);
        }
    }

    [Fact]
    public void Slugs_DoNotCollide_WithTheBaseCatalog()
    {
        Organizations.Concat(SampleCatalog.Organizations).Select(o => o.Slug).Should().OnlyHaveUniqueItems();
    }
}
