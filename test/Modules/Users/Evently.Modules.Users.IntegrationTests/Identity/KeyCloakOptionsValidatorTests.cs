using Evently.Modules.Users.Infrastructure.Identity;
using FluentAssertions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Users.IntegrationTests.Identity;

public sealed class KeyCloakOptionsValidatorTests
{
    private static readonly HostingEnvironment Production = new() { EnvironmentName = Environments.Production };
    private static readonly HostingEnvironment Development = new() { EnvironmentName = Environments.Development };

    private static KeyCloakOptions Options(string? secret = null, string? adminUrl = null, string? tokenUrl = null) => new()
    {
        AdminUrl = adminUrl ?? "https://idp.example.org/admin/realms/evently/",
        TokenUrl = tokenUrl ?? "https://idp.example.org/realms/evently/protocol/openid-connect/token",
        ConfidentialClientId = "evently-confidential-client",
        ConfidentialClientSecret = secret ?? new string('s', 40),
        PublicClientId = "evently-public-client"
    };

    [Fact]
    public void Startup_RefusesTheRepositorySecret_OutsideDevelopment()
    {
        ValidateOptionsResult result = new KeyCloakOptionsValidator(Production)
            .Validate(null, Options(KeyCloakOptions.DevelopmentConfidentialClientSecret));

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("ConfidentialClientSecret");
    }

    [Theory]
    [InlineData("")]
    [InlineData("short")]
    public void Startup_RefusesAMissingOrShortSecret_OutsideDevelopment(string secret)
    {
        ValidateOptionsResult result = new KeyCloakOptionsValidator(Production).Validate(null, Options(secret));

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("ConfidentialClientSecret");
    }

    [Fact]
    public void Startup_RefusesPlainHttp_OutsideDevelopment()
    {
        ValidateOptionsResult result = new KeyCloakOptionsValidator(Production)
            .Validate(null, Options(tokenUrl: "http://idp.example.org/realms/evently/protocol/openid-connect/token"));

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("https");
    }

    [Fact]
    public void Startup_AcceptsAStrongSecretOverHttps_OutsideDevelopment()
    {
        new KeyCloakOptionsValidator(Production).Validate(null, Options()).Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Development_AcceptsTheRepositorySecretOverHttp()
    {
        ValidateOptionsResult result = new KeyCloakOptionsValidator(Development).Validate(
            null,
            Options(KeyCloakOptions.DevelopmentConfidentialClientSecret, "http://evently.identity:8080/admin/realms/evently/", "http://evently.identity:8080/realms/evently/protocol/openid-connect/token"));

        result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public void EveryEnvironment_RefusesAnEmptyConfiguration()
    {
        new KeyCloakOptionsValidator(Development).Validate(null, new KeyCloakOptions()).Failed.Should().BeTrue();
    }
}
