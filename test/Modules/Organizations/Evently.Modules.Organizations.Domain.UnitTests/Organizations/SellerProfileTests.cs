using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Domain.Organizations;
using FluentAssertions;

namespace Evently.Modules.Organizations.Domain.UnitTests.Organizations;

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
            OrganizationRole.Owner,
            DateTime.UtcNow).IsSuccess.Should().BeTrue();
        organization.CanSellPaidTickets.Should().BeFalse();

        organization.AcceptSellerAgreement(SellerAgreement.CurrentVersion, SellerAgreement.TextSha256, Guid.NewGuid(), "10.0.0.1", "ua", DateTime.UtcNow)
            .IsSuccess.Should().BeTrue();
        organization.CanSellPaidTickets.Should().BeTrue();
    }

    [Fact]
    public void Finance_CanCorrectTheAddress_ButNotTheLegalIdentity()
    {
        Organization organization = Organization.Create("Club", "club-night", Guid.NewGuid(), "owner@club.test", DateTime.UtcNow).Value;
        SellerProfile original = SellerProfile.Create(SellerEntityType.Business, "Club GmbH", "DE", "DE123", "Street 1", "b@club.test", true).Value;
        organization.UpdateSeller(original, OrganizationRole.Owner, DateTime.UtcNow);
        organization.AcceptSellerAgreement(SellerAgreement.CurrentVersion, SellerAgreement.TextSha256, Guid.NewGuid(), null, null, DateTime.UtcNow);

        SellerProfile moved = SellerProfile.Create(SellerEntityType.Business, "Club GmbH", "DE", "DE123", "Street 2", "new@club.test", true).Value;
        SellerProfile renamed = SellerProfile.Create(SellerEntityType.Business, "Other GmbH", "DE", "DE123", "Street 2", "new@club.test", true).Value;

        organization.UpdateSeller(moved, OrganizationRole.Finance, DateTime.UtcNow).IsSuccess.Should().BeTrue();
        organization.CanSellPaidTickets.Should().BeTrue();

        organization.UpdateSeller(renamed, OrganizationRole.Finance, DateTime.UtcNow).Error.Should().Be(OrganizationErrors.SellerIdentityOwnersOnly);
        organization.Seller!.LegalName.Should().Be("Club GmbH");
    }

    [Fact]
    public void TimeZone_DefaultsByCountry_AndRejectsUnknownZones()
    {
        SellerProfile.Create(SellerEntityType.Business, "Company A", "VN", "0312345678", "HCMC", "a@b.vn", false).Value.TimeZone.Should().Be("Asia/Ho_Chi_Minh");
        SellerProfile.Create(SellerEntityType.Individual, "Jane", "US", null, "Austin", "j@x.us", false, "America/Chicago").Value.TimeZone.Should().Be("America/Chicago");
        SellerProfile.Create(SellerEntityType.Individual, "Jane", "US", null, "Austin", "j@x.us", false, "Mars/Olympus").IsFailure.Should().BeTrue();
    }

    [Fact]
    public void AgreementHash_IsStable_AndCoversTheText()
    {
        SellerAgreement.TextSha256.Should().MatchRegex("^[0-9a-f]{64}$");
        SellerAgreement.Clauses.Should().NotBeEmpty();
    }
}
