using Evently.Common.Infrastructure.Email;
using FluentAssertions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;

namespace Evently.Common.Infrastructure.UnitTests.Email;

/// <summary>Emails carry addresses, claim links and security alerts. Only a developer's own machine may send them without TLS.</summary>
public sealed class SmtpOptionsValidatorTests
{
    private static bool Accepts(string environment, SmtpOptions options) =>
        new SmtpOptionsValidator(new HostingEnvironment { EnvironmentName = environment }).Validate(null, options).Succeeded;

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void Validate_ShouldRefusePlainSmtp_OutsideDevelopment(string environment) =>
        Accepts(environment, new SmtpOptions { Host = "smtp.example.test", EnableSsl = false }).Should().BeFalse();

    [Fact]
    public void Validate_ShouldAcceptTls_OutsideDevelopment() =>
        Accepts(Environments.Production, new SmtpOptions { Host = "smtp.example.test", EnableSsl = true }).Should().BeTrue();

    [Fact]
    public void Validate_ShouldAcceptPlainSmtp_InDevelopment() =>
        Accepts(Environments.Development, new SmtpOptions { Host = "evently.mailpit", EnableSsl = false }).Should().BeTrue();

    [Fact]
    public void Validate_ShouldAcceptAHostWithoutSmtp() =>
        Accepts(Environments.Production, new SmtpOptions()).Should().BeTrue();
}
