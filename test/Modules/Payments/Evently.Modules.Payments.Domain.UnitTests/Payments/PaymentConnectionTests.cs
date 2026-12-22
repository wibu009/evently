using Evently.Common.Domain;
using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.Domain.UnitTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Payments.Domain.UnitTests.Payments;

public class PaymentConnectionTests : BaseTest
{
    private static readonly DateTime Now = new(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_ShouldNormalizeCurrencies_AndStartPendingVerification()
    {
        Result<PaymentConnection> result = PaymentConnection.Create(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            PaymentConnectionProvider.PayOs,
            PaymentConnectionMode.Live,
            "VN PayOS Main",
            [" vnd ", "usd", "VND"],
            null,
            "client...1234",
            "{\"v\":1}",
            "fp_abc",
            Now);

        result.IsSuccess.Should().BeTrue();
        PaymentConnection conn = result.Value;
        conn.Status.Should().Be(PaymentConnectionStatus.PendingVerification);
        conn.SupportedCurrencies.Should().Be("VND,USD");
        conn.SupportsCurrency("vnd").Should().BeTrue();
        conn.SupportsCurrency("EUR").Should().BeFalse();
        conn.KeyVersion.Should().Be(1);
    }

    [Fact]
    public void MarkVerified_And_MarkNeedsAction_ShouldRaiseExpectedDomainEvents()
    {
        PaymentConnection conn = PaymentConnection.Create(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            PaymentConnectionProvider.Stripe,
            PaymentConnectionMode.Test,
            "Stripe Test",
            ["USD"],
            "pk_test_123",
            "sk_test_...9999",
            "{}",
            null,
            Now).Value;

        conn.MarkVerified(Now.AddMinutes(1), "acct_hash", Now.AddHours(24));

        conn.Status.Should().Be(PaymentConnectionStatus.Active);
        conn.LastVerifiedAtUtc.Should().Be(Now.AddMinutes(1));
        conn.CooldownUntilUtc.Should().Be(Now.AddHours(24));
        AssertDomainEventWasPublished<PaymentConnectionCreatedDomainEvent>(conn);
        AssertDomainEventWasPublished<PaymentConnectionVerifiedDomainEvent>(conn);

        conn.ClearDomainEvents();
        conn.MarkNeedsAction("Revoked key", Now.AddMinutes(5));

        conn.Status.Should().Be(PaymentConnectionStatus.NeedsAction);
        conn.LastError.Should().Be("Revoked key");
        AssertDomainEventWasPublished<PaymentConnectionDegradedDomainEvent>(conn);
    }

    [Fact]
    public void RotateCredentials_ShouldRetainPreviousWebhookSecretForOverlapWindow_AndFailWhenDisabled()
    {
        PaymentConnection conn = PaymentConnection.Create(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            PaymentConnectionProvider.Fake,
            PaymentConnectionMode.Test,
            "Sandbox",
            ["USD"],
            null,
            "fake...1111",
            "{\"v\":1}",
            "fp_1",
            Now).Value;

        conn.MarkVerified(Now);
        conn.ClearDomainEvents();
        Result rotated = conn.RotateCredentials("{\"v\":2}", null, "fake...2222", "fp_2", "enc_prev_whsec", Now.AddHours(1));

        rotated.IsSuccess.Should().BeTrue();
        conn.KeyVersion.Should().Be(2);
        AssertDomainEventWasPublished<PaymentConnectionRotatedDomainEvent>(conn);
        conn.HasActivePreviousWebhookSecret(Now.AddHours(10)).Should().BeTrue();
        conn.HasActivePreviousWebhookSecret(Now.AddHours(PaymentConnection.WebhookSecretOverlapHours + 2)).Should().BeFalse();

        conn.Disable(Now.AddHours(2)).IsSuccess.Should().BeTrue();
        Result disableAgain = conn.Disable(Now.AddHours(3));
        disableAgain.Error.Should().Be(PaymentConnectionErrors.AlreadyDisabled);
    }
}
