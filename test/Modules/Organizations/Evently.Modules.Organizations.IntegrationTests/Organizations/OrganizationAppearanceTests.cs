using Evently.Common.Domain;
using Evently.Common.Domain.Design;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Application.Organizations.AcceptInvitations;
using Evently.Modules.Organizations.Application.Organizations.ChangeOrganizationStatus;
using Evently.Modules.Organizations.Application.Organizations.CreateOrganization;
using Evently.Modules.Organizations.Application.Organizations.GetOrganization;
using Evently.Modules.Organizations.Application.Organizations.InviteMember;
using Evently.Modules.Organizations.Application.Organizations.UpdateOrganizationAppearance;
using Evently.Modules.Organizations.Domain.Organizations;
using Evently.Modules.Organizations.IntegrationTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Organizations.IntegrationTests.Organizations;

public class OrganizationAppearanceTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Owner_CanCustomizeOrganizationLandingPage_AndGetOrganizationReflectsIt()
    {
        await CleanDatabaseAsync();
        string slug = $"opera-{Guid.NewGuid():N}"[..20];
        Guid orgId = (await Sender.Send(new CreateOrganizationCommand(CommandHelpers.ActorId, "owner@opera.test", "Grand Opera House", slug))).Value;

        Result update = await Sender.Send(new UpdateOrganizationAppearanceCommand(
            CommandHelpers.ActorId,
            orgId,
            EventPageLayout.Classical,
            EventTypeface.Imperial,
            EventTexture.ArtDeco,
            EventSurfaceStyle.Classic,
            EventCornerStyle.Arch,
            EventOrnamentStyle.Filigree,
            EventHeadlineStyle.Italic,
            OrganizationEventListStyle.Editorial,
            "#9A6B1E",
            "#FAF5E8",
            "#1D1610",
            "#E5BA64",
            "#120D0A",
            "#F6EFE0",
            "Season 2026 in the main hall.",
            "https://images.unsplash.com/photo-1514525253161-7a46d19cd819",
            "https://images.unsplash.com/photo-1507676184212-d03ab07a01bf",
            "https://grand-opera.example",
            "Vienna, Austria"));

        update.IsSuccess.Should().BeTrue();

        Result<OrganizationResponse> studioOrg = await Sender.Send(new GetOrganizationQuery(CommandHelpers.ActorId, orgId));
        studioOrg.IsSuccess.Should().BeTrue();
        studioOrg.Value.Layout.Should().Be(nameof(EventPageLayout.Classical));
        studioOrg.Value.Typeface.Should().Be(nameof(EventTypeface.Imperial));
        studioOrg.Value.SurfaceStyle.Should().Be(nameof(EventSurfaceStyle.Classic));
        studioOrg.Value.CornerStyle.Should().Be(nameof(EventCornerStyle.Arch));
        studioOrg.Value.OrnamentStyle.Should().Be(nameof(EventOrnamentStyle.Filigree));
        studioOrg.Value.HeadlineStyle.Should().Be(nameof(EventHeadlineStyle.Italic));
        studioOrg.Value.DarkAccentColor.Should().Be("#E5BA64");
        studioOrg.Value.DarkBackgroundColor.Should().Be("#120D0A");
        studioOrg.Value.EventListStyle.Should().Be(nameof(OrganizationEventListStyle.Editorial));
        studioOrg.Value.Location.Should().Be("Vienna, Austria");
    }

    [Fact]
    public async Task RivalAndNonOwnerMembers_CannotModifyOrganizationLandingPage()
    {
        await CleanDatabaseAsync();
        Guid orgId = await Sender.CreateOrganizationAsync(sellerReady: false);

        var managerId = Guid.CreateVersion7();
        const string managerEmail = "mgr@evently.test";
        await Sender.Send(new InviteMemberCommand(CommandHelpers.ActorId, orgId, managerEmail, OrganizationRole.Manager));
        await Sender.Send(new AcceptInvitationsCommand(managerId, managerEmail));

        var rivalId = Guid.CreateVersion7();

        Result managerAttempt = await Sender.Send(new UpdateOrganizationAppearanceCommand(
            managerId, orgId, EventPageLayout.Brutalist, EventTypeface.Mono, EventTexture.Grid,
            EventSurfaceStyle.Brutal, EventCornerStyle.Sharp, EventOrnamentStyle.Stamp, EventHeadlineStyle.Uppercase,
            OrganizationEventListStyle.Lineup, null, null, null, null, null, null, null, null, null, null, null));

        Result rivalAttempt = await Sender.Send(new UpdateOrganizationAppearanceCommand(
            rivalId, orgId, EventPageLayout.Brutalist, EventTypeface.Mono, EventTexture.Grid,
            EventSurfaceStyle.Brutal, EventCornerStyle.Sharp, EventOrnamentStyle.Stamp, EventHeadlineStyle.Uppercase,
            OrganizationEventListStyle.Lineup, null, null, null, null, null, null, null, null, null, null, null));

        managerAttempt.Error.Should().Be(OrganizationErrors.AccessDenied);
        rivalAttempt.Error.Should().Be(OrganizationErrors.AccessDenied);
    }

    [Fact]
    public async Task SuspendedOrganization_CannotUpdateAppearance()
    {
        await CleanDatabaseAsync();
        string slug = $"susp-{Guid.NewGuid():N}"[..20];
        Guid orgId = (await Sender.Send(new CreateOrganizationCommand(CommandHelpers.ActorId, "owner@susp.test", "Suspended Org", slug))).Value;
        await Sender.Send(new ChangeOrganizationStatusCommand(Guid.Empty, orgId, OrganizationStatusAction.Suspend, "Compliance check"));

        Result update = await Sender.Send(new UpdateOrganizationAppearanceCommand(
            CommandHelpers.ActorId, orgId, EventPageLayout.Poster, EventTypeface.Grotesk, EventTexture.Grain,
            EventSurfaceStyle.Poster, EventCornerStyle.Rounded, EventOrnamentStyle.None, EventHeadlineStyle.Uppercase,
            OrganizationEventListStyle.Grid, null, null, null, null, null, null, null, null, null, null, null));

        update.Error.Should().Be(OrganizationErrors.Suspended);
    }
}
