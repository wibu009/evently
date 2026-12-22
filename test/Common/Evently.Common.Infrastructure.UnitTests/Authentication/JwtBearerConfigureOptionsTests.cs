using System.Security.Claims;
using Evently.Common.Application.Authorization;
using Evently.Common.Infrastructure.Authentication;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace Evently.Common.Infrastructure.UnitTests.Authentication;

public sealed class JwtBearerConfigureOptionsTests
{
    private const string ClientId = "evently-public-client";

    private static ClaimsPrincipal Principal(ICollection<Claim>? claims = null) =>
        new(new ClaimsIdentity(claims ?? [], authenticationType: "oidc"));

    private static AuthenticationScheme BearerScheme =>
        new("Bearer", displayName: null, handlerType: typeof(JwtBearerHandler));

    /// <summary>Runs the options' OnTokenValidated handler like the middleware would; the result is the refusal, if any.</summary>
    private static async Task<Exception?> ConfigureAndValidate(
        Dictionary<string, string?> authenticationSettings,
        ClaimsPrincipal principal,
        HostSurface surface = HostSurface.Marketplace)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(authenticationSettings)
            .Build();

        JwtBearerConfigureOptions configureOptions = new(configuration, new HostIdentity(surface));
        JwtBearerOptions options = new()
        {
            Events = new JwtBearerEvents() // the middleware always defaults this before handlers run
        };
        configureOptions.Configure(options);

        TokenValidatedContext context = new(new DefaultHttpContext(), BearerScheme, options)
        {
            Principal = principal
        };

        await options.Events.OnTokenValidated(context);

        return context.Result?.Failure;
    }

    [Fact]
    public async Task Configure_WhenAuthorizedPartyIsConfigured_AcceptsTokensMintedForTheClient()
    {
        // Arrange
        ClaimsPrincipal principal = Principal([new Claim("azp", ClientId)]);
        Exception? refusal = await ConfigureAndValidate(
            new Dictionary<string, string?> { ["Authentication:AuthorizedParty"] = ClientId },
            principal);

        // Assert
        refusal.Should().BeNull();
    }

    [Fact]
    public async Task Configure_AcceptsTokensWhoseAzpCarriesMultipleClients()
    {
        // Arrange — some stacks emit azp as a space-separated multi-value claim.
        ClaimsPrincipal principal = Principal([new Claim("azp", $"other-client {ClientId}")]);
        Exception? refusal = await ConfigureAndValidate(
            new Dictionary<string, string?> { ["Authentication:AuthorizedParty"] = ClientId },
            principal);

        // Assert
        refusal.Should().BeNull();
    }

    [Fact]
    public async Task Configure_RejectsTokensMintedForADifferentClient()
    {
        // Arrange
        ClaimsPrincipal principal = Principal([new Claim("azp", "somewhere-else")]);
        Exception? refusal = await ConfigureAndValidate(
            new Dictionary<string, string?> { ["Authentication:AuthorizedParty"] = ClientId },
            principal);

        // Assert
        refusal!.Message.Should().Match("*not issued for an Evently client*");
    }

    [Fact]
    public async Task PublicHost_RejectsTokensOfTheConsoleClient()
    {
        ClaimsPrincipal principal = Principal([new Claim("azp", AppClients.Console)]);
        Exception? refusal = await ConfigureAndValidate(
            new Dictionary<string, string?> { ["Authentication:AuthorizedParty"] = ClientId },
            principal);

        refusal.Should().NotBeNull();
    }

    [Theory]
    [InlineData(AppClients.Console, true)]
    [InlineData(AppClients.Studio, false)]
    [InlineData(ClientId, false)]
    [InlineData(null, false)]
    public async Task ConsoleHost_AcceptsOnlyItsOwnClient_EvenWithoutAnyConfiguration(string? azp, bool accepted)
    {
        ClaimsPrincipal principal = Principal(azp is null ? [] : [new Claim("azp", azp)]);
        Exception? refusal = await ConfigureAndValidate(new Dictionary<string, string?>(), principal, HostSurface.Console);

        if (accepted)
        {
            refusal.Should().BeNull();
        }
        else
        {
            refusal.Should().NotBeNull();
        }
    }

    [Fact]
    public async Task Configure_AcceptsTokensOfTheStudioClient()
    {
        // Arrange — each endpoint then accepts only its own app (AppPolicies.*).
        ClaimsPrincipal principal = Principal([new Claim("azp", AppClients.Studio)]);
        Exception? refusal = await ConfigureAndValidate(
            new Dictionary<string, string?> { ["Authentication:AuthorizedParty"] = ClientId },
            principal);

        // Assert
        refusal.Should().BeNull();
    }

    [Fact]
    public async Task Configure_RejectsTokensWithoutAnAzpClaim()
    {
        // Arrange
        ClaimsPrincipal principal = Principal([new Claim("aud", "account")]);
        Exception? refusal = await ConfigureAndValidate(
            new Dictionary<string, string?> { ["Authentication:AuthorizedParty"] = ClientId },
            principal);

        // Assert
        refusal!.Message.Should().Match("*missing the authorized party (azp) claim*");
    }

    [Fact]
    public async Task Configure_WhenAuthorizedPartyIsNotConfigured_DoesNotEnforceAzp()
    {
        // Arrange — deployments that have not adopted the direct-azp check remain functional.
        ClaimsPrincipal principal = Principal([new Claim("aud", "account")]);
        Exception? refusal = await ConfigureAndValidate(
            new Dictionary<string, string?>(), // no AuthorizedParty
            principal);

        // Assert
        refusal.Should().BeNull();
    }
}
