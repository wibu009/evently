using Bogus;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Categories.CreateCategory;
using Evently.Modules.Events.Application.Events.CreateEvent;
using Evently.Modules.Events.Application.Events.PublishEvent;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Application.Organizations.CreateOrganization;
using Evently.Modules.Events.Application.Organizations.Seller;
using Evently.Modules.Events.Domain.Organizations;
using Evently.Modules.Events.Application.TicketTypes.CreateTicketType;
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
    /// Creates an organization owned by <see cref="ActorId"/>. By default it is also a ready seller (legal details +
    /// accepted agreement), because paid tickets can't go on sale otherwise.
    /// </summary>
    internal static async Task<Guid> CreateOrganizationAsync(this ISender sender, bool sellerReady = true)
    {
        Result<Guid> result = await sender.Send(new CreateOrganizationCommand(
            ActorId,
            "organizer@evently.test",
            "Test Promotions",
            $"org-{Guid.NewGuid():N}"[..24]));

        if (sellerReady)
        {
            await sender.MakeSellerReadyAsync(result.Value);
        }

        return result.Value;
    }

    internal static async Task MakeSellerReadyAsync(this ISender sender, Guid organizationId)
    {
        Result profile = await sender.Send(new UpdateSellerProfileCommand(
            ActorId, organizationId, SellerEntityType.Business, "Test Promotions GmbH", "DE", "DE123456789",
            "Teststraße 1, 10115 Berlin", "billing@evently.test", VatRegistered: true));
        Result accepted = await sender.Send(new AcceptSellerAgreementCommand(ActorId, organizationId, SellerAgreement.CurrentVersion, SellerAgreement.TextSha256, "127.0.0.1", "integration-tests"));

        if (profile.IsFailure || accepted.IsFailure)
        {
            throw new InvalidOperationException($"Seller setup failed: {profile.Error.Description} {accepted.Error.Description}");
        }
    }

    internal static async Task<Guid> CreateCategoryAsync(this ISender sender, string name)
    {
        Result<Guid> result = await sender.Send(new CreateCategoryCommand(name));

        return result.Value;
    }

    internal static async Task<Guid> CreateEventAsync(
        this ISender sender,
        Guid categoryId,
        DateTime? startsAtUtc = null,
        Guid? organizationId = null)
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
                null));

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
                faker.Random.Decimal(),
                "USD",
                faker.Random.Decimal()));

        return result.Value;
    }
}