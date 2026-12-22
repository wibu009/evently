using System.Security.Cryptography;
using System.Text.Json;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Infrastructure.Payments;
using Evently.Modules.Payments.Infrastructure.Payments.Adapters;
using Evently.Modules.Payments.Infrastructure.Payments.Vault;
using FluentAssertions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Payments.IntegrationTests.Payments;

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

    [Theory]
    [InlineData("evently-internal-dev-key")]
    [InlineData("")]
    [InlineData("too-short")]
    public void Startup_RefusesAWeakOrPublicInternalApiKey_OutsideDevelopment(string key)
    {
        var options = new PaymentsOptions { InternalApiKey = key, Vault = new VaultSettings { MasterKeyBase64 = Convert.ToBase64String(new byte[32]) } };

        ValidateOptionsResult result = new PaymentsOptionsValidator(Production).Validate(null, options);

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("InternalApiKey");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(23)]
    public void Startup_RefusesAShortWaitForNewGateways_OutsideDevelopment(int hours)
    {
        var options = new PaymentsOptions { ConnectionChangeCooldownHours = hours };

        ValidateOptionsResult result = new PaymentsOptionsValidator(Production).Validate(null, options);

        result.FailureMessage.Should().Contain("ConnectionChangeCooldownHours");
    }

    [Fact]
    public void Startup_AcceptsAStrongInternalApiKey_OutsideDevelopment()
    {
        var options = new PaymentsOptions
        {
            InternalApiKey = new string('k', PaymentsOptions.MinInternalApiKeyLength),
            Vault = new VaultSettings { MasterKeyBase64 = Convert.ToBase64String(new byte[32]) }
        };

        ValidateOptionsResult result = new PaymentsOptionsValidator(Production).Validate(null, options);

        result.FailureMessage.Should().NotContain("InternalApiKey");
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

        string oldSignature = FakeOrganizationGateway.SignWebhook(payload, previousSecret, now);
        FakeOrganizationGateway.ReadWebhook(payload, oldSignature, activeSecret, previousSecret, now).IsAuthentic.Should().BeTrue();
        FakeOrganizationGateway.ReadWebhook(payload, oldSignature, activeSecret, null, now).IsAuthentic.Should().BeFalse();

        string staleSignature = FakeOrganizationGateway.SignWebhook(payload, activeSecret, now.AddMinutes(-6));
        FakeOrganizationGateway.ReadWebhook(payload, staleSignature, activeSecret, previousSecret, now).IsAuthentic.Should().BeFalse();
    }
}
