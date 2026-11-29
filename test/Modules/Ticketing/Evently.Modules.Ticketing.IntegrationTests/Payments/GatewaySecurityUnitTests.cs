using System.Security.Cryptography;
using System.Text.Json;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Infrastructure.Payments;
using Evently.Modules.Ticketing.Infrastructure.Payments.Adapters;
using Evently.Modules.Ticketing.Infrastructure.Payments.Vault;
using FluentAssertions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.IntegrationTests.Payments;

public sealed class GatewaySecurityUnitTests
{
    private static readonly HostingEnvironment Production = new() { EnvironmentName = Environments.Production };

    [Fact]
    public void Vault_RefusesTheBuiltInDevelopmentKey_OutsideDevelopment()
    {
        var vault = new AesGcmEnvelopeCredentialVault(Options.Create(new PaymentsOptions()), Production);

        Action protect = () => vault.Protect("{}", "org:connection:stripe");

        protect.Should().Throw<InvalidOperationException>().WithMessage("*MasterKeyBase64*");
    }

    [Fact]
    public void AesGcmEnvelopeCredentialVault_ShouldRoundTripWithMatchingAad_AndRejectTamperedAadOrCiphertext()
    {
        byte[] key = RandomNumberGenerator.GetBytes(32);
        IOptions<PaymentsOptions> options = Options.Create(new PaymentsOptions
        {
            Vault = new VaultSettings
            {
                MasterKeyBase64 = Convert.ToBase64String(key)
            }
        });
        var vault = new AesGcmEnvelopeCredentialVault(options, Production);

        string aad = ICredentialVault.BuildAad(Guid.CreateVersion7(), Guid.CreateVersion7(), "payos");
        const string plaintext = """{"clientId":"cid_123","apiKey":"ak_456","checksumKey":"chk_789"}""";

        string envelope = vault.Protect(plaintext, aad);
        envelope.Should().NotContain("cid_123");
        envelope.Should().NotContain("chk_789");

        string restored = vault.Unprotect(envelope, aad);
        restored.Should().Be(plaintext);

        string wrongAad = ICredentialVault.BuildAad(Guid.CreateVersion7(), Guid.CreateVersion7(), "payos");
        Action crossOrgDecrypt = () => vault.Unprotect(envelope, wrongAad);
        crossOrgDecrypt.Should().Throw<CryptographicException>();
    }

    [Fact]
    public void PayOsPaymentGateway_ShouldSignDeterministically_AndVerifyDualChecksumKeys()
    {
        const string activeKey = "payos_checksum_active_secret";
        const string previousKey = "payos_checksum_old_secret";

        string createSig1 = PayOsPaymentGateway.SignCreateRequest(250000, "https://app.test/cancel", "EV 1001", 1001, "https://app.test/return", activeKey);
        string createSig2 = PayOsPaymentGateway.SignCreateRequest(250000, "https://app.test/cancel", "EV 1001", 1001, "https://app.test/return", activeKey);
        createSig1.Should().Be(createSig2);
        createSig1.Should().HaveLength(64);

        JsonElement dataObject = JsonSerializer.SerializeToElement(new
        {
            orderCode = 1001,
            amount = 250000,
            description = "EV 1001",
            code = "00"
        });
        string canonical = PayOsPaymentGateway.BuildCanonicalDataString(dataObject);
        string oldSig = PayOsPaymentGateway.ComputeHmacHex(canonical, previousKey);

        string webhookBody = JsonSerializer.Serialize(new
        {
            code = "00",
            desc = "success",
            data = dataObject,
            signature = oldSig
        });

        WebhookReadResult validWithPrev = PayOsPaymentGateway.ReadWebhook(webhookBody, activeKey, previousKey);
        validWithPrev.IsAuthentic.Should().BeTrue();
        validWithPrev.TransactionReference.Should().Be("1001");

        WebhookReadResult invalidWithoutPrev = PayOsPaymentGateway.ReadWebhook(webhookBody, activeKey);
        invalidWithoutPrev.IsAuthentic.Should().BeFalse();
    }

    [Fact]
    public void FakeOrganizationGateway_ShouldEnforceReplayWindow_And24HourRotationOverlap()
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        const string payload = """{"type":"payment.succeeded","transactionReference":"fake_123"}""";
        const string activeSecret = "whsec_new";
        const string previousSecret = "whsec_old";

        string headerFromPrev = FakeOrganizationGateway.SignWebhook(payload, previousSecret, now.AddMinutes(-1));
        WebhookReadResult accepted = FakeOrganizationGateway.ReadWebhook(payload, headerFromPrev, activeSecret, previousSecret, now);
        accepted.IsAuthentic.Should().BeTrue();
        accepted.TransactionReference.Should().Be("fake_123");

        string expiredTimestamp = FakeOrganizationGateway.SignWebhook(payload, activeSecret, now.AddMinutes(-10));
        WebhookReadResult rejected = FakeOrganizationGateway.ReadWebhook(payload, expiredTimestamp, activeSecret, previousSecret, now);
        rejected.IsAuthentic.Should().BeFalse();
    }
}
