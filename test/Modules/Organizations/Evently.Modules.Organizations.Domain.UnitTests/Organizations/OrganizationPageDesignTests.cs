#pragma warning disable CA1054 // Tests pass malformed URL strings intentionally.
using Evently.Common.Domain;
using Evently.Common.Domain.Design;
using Evently.Modules.Organizations.Domain.Organizations;
using FluentAssertions;

namespace Evently.Modules.Organizations.Domain.UnitTests.Organizations;

public class OrganizationPageDesignTests
{
    [Fact]
    public void UpdateAppearance_ShouldNormalizeValidOrganizationLandingDesign()
    {
        Organization org = Organization.Create("Vienna Opera House", "vienna-opera", Guid.CreateVersion7(), "owner@opera.test", DateTime.UtcNow).Value;

        var design = new OrganizationPageDesign(
            new EventPageDesign(
                EventPageLayout.Classical,
                EventTypeface.Imperial,
                EventTexture.ArtDeco,
                "#9A6B1E",
                "#FAF5E8",
                "#1D1610",
                "Season 2026",
                "https://images.unsplash.com/photo-1514525253161-7a46d19cd819",
                EventSurfaceStyle.Classic,
                EventCornerStyle.Arch,
                EventOrnamentStyle.Filigree,
                EventHeadlineStyle.TitleCase,
                "#E5BA64",
                "#120D0A",
                "#F6EFE0"),
            OrganizationEventListStyle.Editorial,
            "https://images.unsplash.com/photo-1507676184212-d03ab07a01bf",
            "https://vienna-opera.example",
            "Vienna, Austria");

        Result result = org.UpdateAppearance(design);

        result.IsSuccess.Should().BeTrue();
        org.Layout.Should().Be(EventPageLayout.Classical);
        org.EventListStyle.Should().Be(OrganizationEventListStyle.Editorial);
        org.WebsiteUrl.Should().Be("https://vienna-opera.example/");
        org.Location.Should().Be("Vienna, Austria");
    }

    [Fact]
    public void UpdateAppearance_ShouldBlockSuspendedOrganizations()
    {
        Organization org = Organization.Create("Blocked Org", "blocked-org", Guid.CreateVersion7(), "owner@blocked.test", DateTime.UtcNow).Value;
        org.Suspend("Policy breach", DateTime.UtcNow);

        Result result = org.UpdateAppearance(new OrganizationPageDesign(
            new EventPageDesign(EventPageLayout.Poster, EventTypeface.Grotesk, EventTexture.Grain, null, null, null, null, null)));

        result.Error.Should().Be(OrganizationErrors.Suspended);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,hi")]
    [InlineData("ftp://example.com")]
    public void Normalize_ShouldRejectUnsafeWebsiteUrls(string badUrl)
    {
        var design = new OrganizationPageDesign(
            new EventPageDesign(EventPageLayout.Poster, EventTypeface.Grotesk, EventTexture.Grain, null, null, null, null, null),
            WebsiteUrl: badUrl);

        Result<OrganizationPageDesign> result = design.Normalize();

        result.Error.Should().Be(OrganizationErrors.InvalidWebsiteUrl);
    }
}
