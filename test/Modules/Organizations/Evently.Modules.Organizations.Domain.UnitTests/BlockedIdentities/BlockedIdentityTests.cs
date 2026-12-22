using Evently.Modules.Organizations.Domain.BlockedIdentities;
using FluentAssertions;

namespace Evently.Modules.Organizations.Domain.UnitTests.BlockedIdentities;

public class BlockedIdentityTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void BlockedIdentity_ShouldProduceDeterministicHashes_AndDeactivate()
    {
        string h1 = BlockedIdentity.ComputeHash(BlockedIdentityKind.BillingEmail, "  Fraud@Example.COM ");
        string h2 = BlockedIdentity.ComputeHash(BlockedIdentityKind.BillingEmail, "fraud@example.com");
        h1.Should().Be(h2);

        var blocked = BlockedIdentity.Create(
            BlockedIdentityKind.TaxId,
            "079123456789",
            Guid.CreateVersion7(),
            "Repeated fraud",
            Guid.CreateVersion7(),
            Now);

        blocked.IsActive.Should().BeTrue();
        blocked.MaskedHint.Should().Be("07***89");
        blocked.Deactivate();
        blocked.IsActive.Should().BeFalse();
    }
}
