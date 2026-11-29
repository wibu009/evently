using Evently.Common.Domain;
using Evently.Modules.Events.Domain.Organizations;
using FluentAssertions;

namespace Evently.Modules.Events.Domain.UnitTests.Organizations;

public class SellerProfileTests
{
    [Theory]
    [InlineData(SellerEntityType.Business, "DE", null)]
    [InlineData(SellerEntityType.Individual, "VN", null)]
    [InlineData(SellerEntityType.Individual, "DE", "=1+1")]
    public void Rejects_MissingOrUnsafeTaxNumbers_WhereTheSellerNeedsOne(SellerEntityType type, string country, string? taxId)
    {
        Result<SellerProfile> result = SellerProfile.Create(type, "Seller", country, taxId, "1 Street", "a@b.co", vatRegistered: false);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Organizations.InvalidSellerProfile");
    }

    [Fact]
    public void AllowsAForeignIndividual_WithoutATaxNumber()
    {
        Result<SellerProfile> result = SellerProfile.Create(
            SellerEntityType.Individual, "  Jane Doe ", "us", null, "1 Main St, Austin TX", " Jane@Example.com ", vatRegistered: false);

        result.IsSuccess.Should().BeTrue();
        result.Value.LegalName.Should().Be("Jane Doe");
        result.Value.CountryCode.Should().Be("US");
        result.Value.BillingEmail.Should().Be("jane@example.com");
    }

    [Fact]
    public void Organization_CanSellPaidTickets_OnlyWithProfileAndCurrentAgreement()
    {
        Organization organization = Organization.Create("Club", "club-night", Guid.NewGuid(), "owner@club.test", DateTime.UtcNow).Value;
        organization.CanSellPaidTickets.Should().BeFalse();

        organization.UpdateSeller(
            SellerProfile.Create(SellerEntityType.Business, "Club GmbH", "DE", "DE123", "Street 1", "b@club.test", true).Value,
            DateTime.UtcNow);
        organization.CanSellPaidTickets.Should().BeFalse();

        organization.AcceptSellerAgreement(SellerAgreement.CurrentVersion, Guid.NewGuid(), "10.0.0.1", DateTime.UtcNow).IsSuccess.Should().BeTrue();
        organization.CanSellPaidTickets.Should().BeTrue();
    }
}
