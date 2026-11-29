using Evently.Common.Domain;
using Evently.Modules.Events.Application.Events.PublishEvent;
using Evently.Modules.Events.Application.Organizations.Seller;
using Evently.Modules.Events.Application.TicketTypes.CreateTicketType;
using Evently.Modules.Events.Domain.Organizations;
using Evently.Modules.Events.IntegrationTests.Abstractions;
using FluentAssertions;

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

        Result refused = await Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, paid));
        refused.Error.Should().Be(OrganizationErrors.SellerNotReady);

        await Sender.MakeSellerReadyAsync(organizationId);

        (await Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, paid))).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Agreement_NeedsTheLegalDetailsFirst_AndTheCurrentVersion()
    {
        Guid organizationId = await Sender.CreateOrganizationAsync(sellerReady: false);

        Result early = await Sender.Send(new AcceptSellerAgreementCommand(CommandHelpers.ActorId, organizationId, SellerAgreement.CurrentVersion, null));
        early.Error.Should().Be(OrganizationErrors.SellerProfileMissing);

        (await Sender.Send(new UpdateSellerProfileCommand(
            CommandHelpers.ActorId, organizationId, SellerEntityType.Individual, "Nguyễn Văn An", "VN", "079123456789",
            "12 Lê Lợi, Quận 1, TP. Hồ Chí Minh", "an@example.vn", VatRegistered: false))).IsSuccess.Should().BeTrue();

        Result stale = await Sender.Send(new AcceptSellerAgreementCommand(CommandHelpers.ActorId, organizationId, "2020-01-01", null));
        stale.Error.Should().Be(OrganizationErrors.SellerAgreementOutdated);

        (await Sender.Send(new AcceptSellerAgreementCommand(CommandHelpers.ActorId, organizationId, SellerAgreement.CurrentVersion, "203.0.113.7")))
            .IsSuccess.Should().BeTrue();

        SellerProfileResponse profile = (await Sender.Send(new GetSellerProfileQuery(CommandHelpers.ActorId, organizationId))).Value;
        profile.CanSellPaidTickets.Should().BeTrue();
        profile.AcceptedAgreementVersion.Should().Be(SellerAgreement.CurrentVersion);
        profile.Seller!.LegalName.Should().Be("Nguyễn Văn An");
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
}
