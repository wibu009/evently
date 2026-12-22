using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Application.Organizations.CreateOrganization;
using Evently.Modules.Organizations.Application.Organizations.Seller;
using MediatR;

namespace Evently.Modules.Organizations.IntegrationTests.Abstractions;

internal static class CommandHelpers
{
    internal static readonly Guid ActorId = Guid.CreateVersion7();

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
            ActorId,
            organizationId,
            SellerEntityType.Business,
            "Test Promotions GmbH",
            "DE",
            "DE123456789",
            "Teststraße 1, 10115 Berlin",
            "billing@evently.test",
            VatRegistered: true));

        Result accepted = await sender.Send(new AcceptSellerAgreementCommand(
            ActorId,
            organizationId,
            SellerAgreement.CurrentVersion,
            SellerAgreement.TextSha256,
            "127.0.0.1",
            "integration-tests"));

        if (profile.IsFailure || accepted.IsFailure)
        {
            throw new InvalidOperationException($"Seller setup failed: {profile.Error.Description} {accepted.Error.Description}");
        }
    }
}
