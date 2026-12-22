using System.Security.Claims;
using Evently.Common.Application.Authorization;
using Evently.Common.Infrastructure.Authentication;
using Evently.Common.Infrastructure.Authorization;
using Evently.Common.Presentation.Endpoints;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Common.Infrastructure.UnitTests.Authorization;

/// <summary>The check for endpoints where only some requests are sensitive follows the policy exactly.</summary>
public class RecentSignInTests
{
    [Theory]
    [InlineData("2", 60, false)]
    [InlineData("2", StepUpPolicies.RecentAuthenticationSeconds + 120, true)]
    [InlineData("1", 60, true)]
    [InlineData("2", null, true)]
    public async Task IsMissing_UnlessASecondFactorWasUsedRecently(string acr, int? secondsAgo, bool missing)
    {
        List<Claim> claims = [new("acr", acr)];
        if (secondsAgo is { } age)
        {
            claims.Add(new Claim("auth_time", DateTimeOffset.UtcNow.AddSeconds(-age).ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        await using ServiceProvider services = Services();
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));

        (await RecentSignIn.IsMissingAsync(services.GetRequiredService<IAuthorizationService>(), user)).Should().Be(missing);
    }

    [Fact]
    public async Task TheChallenge_TellsTheClientWhatToAskFor()
    {
        var context = new DefaultHttpContext();

        await RecentSignIn.Challenge().ExecuteAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
        context.Response.Headers.WWWAuthenticate.ToString().Should()
            .Contain("insufficient_user_authentication").And.Contain("acr_values=\"2\"").And.Contain("max_age=\"900\"");
    }

    private static ServiceProvider Services() => new ServiceCollection()
        .AddLogging()
        .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
        .AddSingleton(new HostIdentity(HostSurface.Marketplace))
        .AddSingleton<IAuthorizationHandler, StepUpAuthorizationHandler>()
        .AddAuthorizationCore(o => o.AddPolicy(
            StepUpPolicies.RecentSensitiveAction,
            p => p.AddRequirements(new StepUpRequirement(StepUpPolicies.SensitiveActionLoa, StepUpPolicies.RecentAuthenticationSeconds))))
        .BuildServiceProvider();
}
