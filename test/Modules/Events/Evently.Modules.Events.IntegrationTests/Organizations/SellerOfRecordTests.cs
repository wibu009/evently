using Evently.Common.Domain;
using Evently.Modules.Events.Application.Events.PublishEvent;
using Evently.Modules.Events.Application.Organizations.Seller;
using Evently.Modules.Events.Application.TicketTypes.CreateTicketType;
using Evently.Modules.Events.Domain.Organizations;
using Evently.Modules.Events.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Events.IntegrationTests.Organizations;

public class SellerOfRecordTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private async Task<Guid> EventWithTierAsync(Guid organizationId, decimal price)
    {
        Guid categoryId = await Sender.CreateCategoryAsync(Faker.Music.Genre());
        Guid eventId = await Sender.CreateEventAsync(categoryId, DateTime.UtcNow.AddDays(10), organizationId);
        Result<Guid> tier = await Sender.Send(new CreateTicketTypeCommand(CommandHelpers.ActorId, eventId, "GA", price, "USD", 50m));
        tier.IsSuccess.Should().BeTrue();

        return eventId;
    }

    [Fact]
    public async Task PaidTickets_CannotGoOnSale_UntilTheSellerIsOnRecord()
    {
        Guid organizationId = await Sender.CreateOrganizationAsync(sellerReady: false);
        Guid paid = await EventWithTierAsync(organizationId, 25m);

        Result refused = await Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, paid, CommandHelpers.Attestation));
        refused.Error.Should().Be(OrganizationErrors.SellerNotReady);

        await Sender.MakeSellerReadyAsync(organizationId);

        (await Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, paid, CommandHelpers.Attestation))).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Agreement_NeedsTheLegalDetailsFirst_AndTheCurrentVersion()
    {
        Guid organizationId = await Sender.CreateOrganizationAsync(sellerReady: false);

        Result early = await Sender.Send(new AcceptSellerAgreementCommand(CommandHelpers.ActorId, organizationId, SellerAgreement.CurrentVersion, SellerAgreement.TextSha256, null));
        early.Error.Should().Be(OrganizationErrors.SellerProfileMissing);

        (await Sender.Send(new UpdateSellerProfileCommand(
            CommandHelpers.ActorId, organizationId, SellerEntityType.Individual, "Nguyen Van An", "VN", "079123456789",
            "12 Le Loi St, District 1, Ho Chi Minh City", "an@example.vn", VatRegistered: false))).IsSuccess.Should().BeTrue();

        Result stale = await Sender.Send(new AcceptSellerAgreementCommand(CommandHelpers.ActorId, organizationId, "2020-01-01", SellerAgreement.TextSha256, null));
        stale.Error.Should().Be(OrganizationErrors.SellerAgreementOutdated);

        (await Sender.Send(new AcceptSellerAgreementCommand(CommandHelpers.ActorId, organizationId, SellerAgreement.CurrentVersion, SellerAgreement.TextSha256, "203.0.113.7", "Mozilla/5.0 test")))
            .IsSuccess.Should().BeTrue();

        SellerProfileResponse profile = (await Sender.Send(new GetSellerProfileQuery(CommandHelpers.ActorId, organizationId))).Value;
        profile.CanSellPaidTickets.Should().BeTrue();
        profile.AcceptedAgreementVersion.Should().Be(SellerAgreement.CurrentVersion);
        profile.Seller!.LegalName.Should().Be("Nguyen Van An");
        profile.Seller.CountryCode.Should().Be("VN");
    }

    [Fact]
    public async Task OnlyMembersWithFinanceRights_CanSeeOrChangeTheSeller()
    {
        Guid organizationId = await Sender.CreateOrganizationAsync();
        var stranger = Guid.CreateVersion7();

        Result<SellerProfileResponse> read = await Sender.Send(new GetSellerProfileQuery(stranger, organizationId));
        Result write = await Sender.Send(new UpdateSellerProfileCommand(
            stranger, organizationId, SellerEntityType.Business, "Hijack Ltd", "GB", "GB1", "1 Road", "x@y.z", false));

        read.Error.Should().Be(OrganizationErrors.AccessDenied);
        write.Error.Should().Be(OrganizationErrors.AccessDenied);
    }

    [Fact]
    public async Task Acceptance_QuotesTheExactText_AndIsKeptAsAppendOnlyEvidence()
    {
        Guid organizationId = await Sender.CreateOrganizationAsync(sellerReady: false);
        (await Sender.Send(new UpdateSellerProfileCommand(
            CommandHelpers.ActorId, organizationId, SellerEntityType.Business, "Evidence GmbH", "DE", "DE999",
            "Street 1, Berlin", "b@evidence.test", VatRegistered: true))).IsSuccess.Should().BeTrue();

        Result wrongText = await Sender.Send(new AcceptSellerAgreementCommand(
            CommandHelpers.ActorId, organizationId, SellerAgreement.CurrentVersion, new string('0', 64), "198.51.100.1"));
        wrongText.Error.Should().Be(OrganizationErrors.SellerAgreementOutdated);

        (await Sender.Send(new AcceptSellerAgreementCommand(
            CommandHelpers.ActorId, organizationId, SellerAgreement.CurrentVersion, SellerAgreement.TextSha256, "198.51.100.1", "Mozilla/5.0 evidence")))
            .IsSuccess.Should().BeTrue();

        SellerAgreementAcceptance record = await DbContext.Set<SellerAgreementAcceptance>().SingleAsync(a => a.OrganizationId == organizationId);
        record.AgreementTextSha256.Should().Be(SellerAgreement.TextSha256);
        record.ClientIp.Should().Be("198.51.100.1");
        record.UserAgent.Should().Be("Mozilla/5.0 evidence");
        record.SellerSnapshot.Should().Contain("Evidence GmbH");

        Func<Task> tamper = () => DbContext.Database.ExecuteSqlRawAsync(
            "UPDATE events.organization_seller_agreements SET client_ip = '0.0.0.0' WHERE organization_id = {0}", organizationId);
        await tamper.Should().ThrowAsync<Exception>().WithMessage("*append-only*");
    }

    [Fact]
    public async Task ChangingTheLegalIdentity_RequiresAcceptingAgain()
    {
        Guid organizationId = await Sender.CreateOrganizationAsync();
        (await Sender.Send(new GetSellerProfileQuery(CommandHelpers.ActorId, organizationId))).Value.CanSellPaidTickets.Should().BeTrue();

        (await Sender.Send(new UpdateSellerProfileCommand(
            CommandHelpers.ActorId, organizationId, SellerEntityType.Business, "Renamed Promotions GmbH", "DE", "DE123456789",
            "Teststraße 1, 10115 Berlin", "billing@evently.test", VatRegistered: true))).IsSuccess.Should().BeTrue();

        SellerProfileResponse profile = (await Sender.Send(new GetSellerProfileQuery(CommandHelpers.ActorId, organizationId))).Value;
        profile.CanSellPaidTickets.Should().BeFalse();
        profile.AcceptedAgreementVersion.Should().BeNull();
        profile.Seller!.TimeZone.Should().Be("Europe/Berlin");
    }

    [Fact]
    public async Task CorrectingTheAddress_KeepsTheAcceptance()
    {
        Guid organizationId = await Sender.CreateOrganizationAsync();

        (await Sender.Send(new UpdateSellerProfileCommand(
            CommandHelpers.ActorId, organizationId, SellerEntityType.Business, "Test Promotions GmbH", "DE", "DE123456789",
            "Neue Straße 9, 10115 Berlin", "accounts@evently.test", VatRegistered: true))).IsSuccess.Should().BeTrue();

        (await Sender.Send(new GetSellerProfileQuery(CommandHelpers.ActorId, organizationId))).Value.CanSellPaidTickets.Should().BeTrue();
    }
}
