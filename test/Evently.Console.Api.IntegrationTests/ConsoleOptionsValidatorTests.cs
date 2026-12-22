using System.Security.Claims;
using Evently.Console.Api.Security;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;

namespace Evently.Console.Api.IntegrationTests;

/// <summary>An unsafe staff host does not start, and an unreadable token carries no role.</summary>
#pragma warning disable CA1515
public sealed class ConsoleOptionsValidatorTests
#pragma warning restore CA1515
{
    private static readonly Dictionary<string, string?> Production = new()
    {
        ["Console:AllowedNetworks:0"] = "10.8.0.0/16",
        ["Console:AllowedOrigins:0"] = "https://console.example.com",
        ["Console:DataProtection:AlertEmail"] = "security@example.com",
        ["Email:Smtp:Host"] = "smtp.example.com",
        ["Authentication:Audience"] = "evently-console-api",
        ["Authentication:MetadataAddress"] = "https://id.example.com/realms/evently-staff/.well-known/openid-configuration",
        ["Authentication:TokenValidationParameters:ValidIssuers:0"] = "https://id.example.com/realms/evently-staff"
    };

    private static bool Starts(string key, string? value, string environment)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>(Production) { [key] = value })
            .Build();
        ConsoleOptions options = configuration.GetSection(ConsoleOptions.SectionName).Get<ConsoleOptions>() ?? new ConsoleOptions();

        return new ConsoleOptionsValidator(new HostingEnvironment { EnvironmentName = environment }, configuration)
            .Validate(null, options)
            .Succeeded;
    }

    [Fact]
    public void ACompleteProductionConfiguration_Starts()
    {
        Starts("Unrelated", "x", Environments.Production).Should().BeTrue();
    }

    [Theory]
    [InlineData("Console:AllowedNetworks:0", "0.0.0.0/0")]
    [InlineData("Console:AllowedNetworks:0", "::/0")]
    [InlineData("Console:AllowedNetworks:0", "office")]
    [InlineData("Console:AllowedOrigins:0", "http://console.example.com")]
    [InlineData("Console:AllowedOrigins:0", "*")]
    [InlineData("Console:DataProtection:AlertEmail", "")]
    [InlineData("Console:DataProtection:DailyExports", "100000")]
    [InlineData("Console:DataProtection:DeniedAttemptsBeforeLock", "0")]
    [InlineData("Email:Smtp:Host", "")]
    [InlineData("Authentication:Audience", "")]
    [InlineData("Authentication:Audience", "account")]
    [InlineData("Authentication:RequireHttpsMetadata", "false")]
    [InlineData("Authentication:MetadataAddress", "http://id.example.com/realms/evently-staff")]
    [InlineData("Authentication:TokenValidationParameters:ValidIssuers:0", "http://id.example.com/realms/evently-staff")]
    [InlineData("Authentication:TokenValidationParameters:ValidIssuers:0", "")]
    public void AnUnsafeProductionConfiguration_DoesNotStart(string key, string value)
    {
        Starts(key, value, Environments.Production).Should().BeFalse();
        Starts(key, value, Environments.Staging).Should().BeFalse();
    }

    [Theory]
    [InlineData("""{"roles":["administrator"]}""", true)]
    [InlineData("""{"roles":["Administrator"]}""", false)]
    [InlineData("""{"roles":"administrator"}""", false)]
    [InlineData("""{"roles":[1,null]}""", false)]
    [InlineData("""["administrator"]""", false)]
    [InlineData("not json", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void TheStaffRole_IsReadFromTheRealmRolesOnly(string? realmAccess, bool isStaff)
    {
        Claim[] claims = realmAccess is null ? [] : [new Claim("realm_access", realmAccess)];

        StaffClaimsTransformation.HasStaffRole(new ClaimsPrincipal(new ClaimsIdentity(claims, "test"))).Should().Be(isStaff);
    }
}
