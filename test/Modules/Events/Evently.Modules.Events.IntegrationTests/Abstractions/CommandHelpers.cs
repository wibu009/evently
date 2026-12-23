using Bogus;
using Evently.Common.Domain;
using Evently.Common.Domain.Design;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Categories.CreateCategory;
using Evently.Modules.Events.Application.Events.CreateEvent;
using Evently.Modules.Events.Application.Events.PublishEvent;
using Evently.Modules.Events.Application.Organizations.SyncReplicas;
using Evently.Modules.Events.Application.TicketTypes.CreateTicketType;
using Evently.Modules.Events.Domain.Events;
using MediatR;

namespace Evently.Modules.Events.IntegrationTests.Abstractions;

internal static class CommandHelpers
{
    /// <summary>The organizer's publishing declaration, as Studio sends it.</summary>
    internal static readonly PublishAttestationInput Attestation = new(
        EventPublishAttestationPolicy.CurrentVersion,
        EventPublishAttestationPolicy.TextSha256,
        null,
        "127.0.0.1",
        "integration-tests");

    /// <summary>The organizer every test acts as; owner of the organizations created below.</summary>
    internal static readonly Guid ActorId = Guid.CreateVersion7();

    /// <summary>
    /// Seeds an organization replica owned by <see cref="ActorId"/> in the Events schema. By default it is also
    /// marked seller-ready (legal details + accepted agreement), because paid tickets can't go on sale otherwise.
    /// </summary>
    internal static async Task<Guid> CreateOrganizationAsync(
        this ISender sender,
        bool sellerReady = true,
        Guid? ownerId = null,
        OrganizationStatus status = OrganizationStatus.Unverified)
    {
        var organizationId = Guid.CreateVersion7();
        DateTime now = DateTime.UtcNow;

        await sender.Send(new ApplyOrganizationProfileChangeCommand(
            organizationId,
            "Test Promotions",
            $"org-{Guid.NewGuid():N}"[..24],
            Description: null,
            status,
            VerificationRequestedAtUtc: null,
            EventPageLayout.Poster,
            EventTypeface.Grotesk,
            EventTexture.Grain,
            EventSurfaceStyle.Poster,
            EventCornerStyle.Rounded,
            EventOrnamentStyle.None,
            EventHeadlineStyle.Uppercase,
            OrganizationEventListStyle.Grid,
            AccentColor: null,
            BackgroundColor: null,
            ForegroundColor: null,
            DarkAccentColor: null,
            DarkBackgroundColor: null,
            DarkForegroundColor: null,
            Tagline: null,
            HeroBannerUrl: null,
            LogoUrl: null,
            WebsiteUrl: null,
            Location: null,
            ChangedAtUtc: now));

        await sender.Send(new ApplyOrganizationMembershipChangeCommand(
            organizationId,
            ownerId ?? ActorId,
            OrganizationRole.Owner,
            IsMember: true,
            ChangedAtUtc: now));

        if (sellerReady)
        {
            await sender.MakeSellerReadyAsync(organizationId);
        }

        return organizationId;
    }

    internal static async Task MakeSellerReadyAsync(this ISender sender, Guid organizationId)
    {
        DateTime now = DateTime.UtcNow.AddSeconds(1);

        await sender.Send(new ApplyOrganizationSellerChangeCommand(
            organizationId,
            "Test Promotions GmbH",
            (int)SellerEntityType.Business,
            "Test Promotions GmbH",
            "DE",
            "DE123456789",
            "Teststraße 1, 10115 Berlin",
            "billing@evently.test",
            VatRegistered: true,
            SellerAgreement.CurrentVersion,
            "Europe/Berlin",
            now));

        await sender.Send(new ApplySellerAgreementAcceptanceCommand(
            Guid.CreateVersion7(),
            organizationId,
            SellerAgreement.CurrentVersion,
            SellerAgreement.TextSha256,
            ActorId,
            now,
            "127.0.0.1",
            "integration-tests",
            "{\"legalName\":\"Test Promotions GmbH\"}"));
    }

    internal static Task SetOrganizationStatusAsync(this ISender sender, Guid organizationId, OrganizationStatus status) =>
        sender.Send(new ApplyOrganizationStatusChangeCommand(organizationId, status, DateTime.UtcNow.AddSeconds(2)));

    internal static Task AddMemberReplicaAsync(this ISender sender, Guid organizationId, Guid userId, OrganizationRole role) =>
        sender.Send(new ApplyOrganizationMembershipChangeCommand(organizationId, userId, role, IsMember: true, DateTime.UtcNow.AddSeconds(1)));

    internal static async Task<Guid> CreateCategoryAsync(this ISender sender, string name)
    {
        Result<Guid> result = await sender.Send(new CreateCategoryCommand(name));

        return result.Value;
    }

    internal static async Task<Guid> CreateEventAsync(
        this ISender sender,
        Guid categoryId,
        DateTime? startsAtUtc = null,
        Guid? organizationId = null,
        string? currency = "USD")
    {
        var faker = new Faker();
        Result<Guid> result = await sender.Send(
            new CreateEventCommand(
                ActorId,
                organizationId ?? await sender.CreateOrganizationAsync(),
                categoryId,
                faker.Music.Genre(),
                faker.Music.Genre(),
                faker.Address.StreetAddress(),
                startsAtUtc ?? DateTime.UtcNow.AddMinutes(10),
                null,
                currency));

        return result.Value;
    }

    internal static async Task<Guid> CreateTicketTypeAsync(this ISender sender, Guid eventId)
    {
        var faker = new Faker();
        Result<Guid> result = await sender.Send(
            new CreateTicketTypeCommand(
                ActorId,
                eventId,
                faker.Commerce.ProductName(),
                20m,
                "USD",
                40m));

        return result.Value;
    }
}
