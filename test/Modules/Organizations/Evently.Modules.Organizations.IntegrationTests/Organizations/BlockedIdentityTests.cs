using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Application.BlockedIdentities;
using Evently.Modules.Organizations.Application.Events;
using Evently.Modules.Organizations.Application.Organizations.CreateOrganization;
using Evently.Modules.Organizations.Application.Organizations.GetOrganization;
using Evently.Modules.Organizations.Application.Organizations.Seller;
using Evently.Modules.Organizations.Domain.BlockedIdentities;
using Evently.Modules.Organizations.Domain.Organizations;
using Evently.Modules.Organizations.IntegrationTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Organizations.IntegrationTests.Organizations;

public class BlockedIdentityTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Add_List_AndRemoveBlockedIdentity_ShouldWork()
    {
        await CleanDatabaseAsync();
        var moderatorId = Guid.CreateVersion7();

        Result<BlockedIdentityResponse> added = await Sender.Send(new AddBlockedIdentityCommand(
            moderatorId,
            BlockedIdentityKind.BillingEmail,
            "fraud@example.com",
            "Repeated scam listings"));

        added.IsSuccess.Should().BeTrue();
        added.Value.IsActive.Should().BeTrue();

        Result<IReadOnlyList<BlockedIdentityResponse>> active = await Sender.Send(new GetBlockedIdentitiesQuery(ActiveOnly: true));
        active.Value.Should().ContainSingle(b => b.Id == added.Value.Id);

        (await Sender.Send(new RemoveBlockedIdentityCommand(moderatorId, added.Value.Id))).IsSuccess.Should().BeTrue();

        Result<IReadOnlyList<BlockedIdentityResponse>> afterRemove = await Sender.Send(new GetBlockedIdentitiesQuery(ActiveOnly: true));
        afterRemove.Value.Should().BeEmpty();
    }

    [Fact]
    public async Task EventTakedownEnforcement_ShouldSuspendOrganization_AndBlockOwnerFromReopening()
    {
        await CleanDatabaseAsync();
        var ownerId = Guid.CreateVersion7();
        Result<Guid> orgResult = await Sender.Send(new CreateOrganizationCommand(
            ownerId, "banned@example.com", "Shell Org", $"shell-{Guid.NewGuid():N}"[..24]));
        orgResult.IsSuccess.Should().BeTrue();
        Guid orgId = orgResult.Value;

        (await Sender.Send(new UpdateSellerProfileCommand(
            ownerId, orgId, SellerEntityType.Business, "Shell Org LLC", "US", "US99999999",
            "100 Main St, Austin", "banned@example.com", VatRegistered: false))).IsSuccess.Should().BeTrue();
        (await Sender.Send(new AcceptSellerAgreementCommand(
            ownerId, orgId, SellerAgreement.CurrentVersion, SellerAgreement.TextSha256, "198.51.100.7", "Evently.Tests/1.0"))).IsSuccess.Should().BeTrue();

        var eventId = Guid.CreateVersion7();
        await Sender.Send(new SyncOrganizationEventCommand(eventId, orgId, Status: 1, DateTime.UtcNow.AddDays(5), null, DateTime.UtcNow));

        var moderatorId = Guid.CreateVersion7();
        Result enforced = await Sender.Send(new ApplyEventTakedownEnforcementCommand(
            eventId,
            orgId,
            moderatorId,
            "COPYRIGHT",
            SuspendOrganization: true,
            BlacklistIdentities: true,
            DateTime.UtcNow));
        enforced.IsSuccess.Should().BeTrue();

        Result<OrganizationResponse> org = await Sender.Send(new GetOrganizationQuery(ownerId, orgId));
        org.Value.Status.Should().Be(nameof(OrganizationStatus.Suspended));

        Result<Guid> blockedNewOrg = await Sender.Send(new CreateOrganizationCommand(
            ownerId, "banned@example.com", "Second Shell Org", $"shell-{Guid.NewGuid():N}"[..24]));
        blockedNewOrg.Error.Should().Be(OrganizationErrors.IdentityBlocked);
    }
}
