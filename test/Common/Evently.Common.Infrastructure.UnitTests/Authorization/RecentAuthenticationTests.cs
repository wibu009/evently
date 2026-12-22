using System.Security.Claims;
using Evently.Common.Application.Authorization;
using Evently.Common.Infrastructure.Authorization;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Evently.Common.Infrastructure.UnitTests.Authorization;

public sealed class RecentAuthenticationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    private static ClaimsPrincipal User(string? authTime, string acr = "2")
    {
        List<Claim> claims = [new("acr", acr)];
        if (authTime is not null)
        {
            claims.Add(new Claim("auth_time", authTime));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "oidc"));
    }

    private static string SecondsAgo(int seconds) => Now.AddSeconds(-seconds).ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static StepUpRequirement Recent() => new(StepUpPolicies.SensitiveActionLoa, StepUpPolicies.RecentAuthenticationSeconds);

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static async Task<bool> SucceedsAsync(ClaimsPrincipal user, bool enforced = true, HostSurface surface = HostSurface.Marketplace)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Authentication:StepUp:Enforced"] = enforced.ToString() })
            .Build();
        var handler = new StepUpAuthorizationHandler(configuration, new HostIdentity(surface), new FixedClock(Now));
        var context = new AuthorizationHandlerContext([Recent()], user, resource: null);

        await handler.HandleAsync(context);

        return context.HasSucceeded;
    }

    [Fact]
    public async Task ARecentSignIn_Passes()
    {
        (await SucceedsAsync(User(SecondsAgo(60)))).Should().BeTrue();
    }

    [Fact]
    public async Task TheLimit_IsInclusive()
    {
        (await SucceedsAsync(User(SecondsAgo(StepUpPolicies.RecentAuthenticationSeconds)))).Should().BeTrue();
        (await SucceedsAsync(User(SecondsAgo(StepUpPolicies.RecentAuthenticationSeconds + 1)))).Should().BeFalse();
    }

    [Fact]
    public async Task AnOldSignIn_IsRefused_EvenWithTheSecondFactor()
    {
        (await SucceedsAsync(User(SecondsAgo(3 * 3600)))).Should().BeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("yesterday")]
    [InlineData("-5")]
    [InlineData("99999999999999999999")]
    [InlineData("253402300800")]
    public async Task AMissingOrMalformedAuthTime_FailsClosed(string? authTime)
    {
        (await SucceedsAsync(User(authTime))).Should().BeFalse();
    }

    [Fact]
    public async Task AuthTimeInTheFuture_IsRefusedBeyondClockSkew()
    {
        (await SucceedsAsync(User(SecondsAgo(-30)))).Should().BeTrue();
        (await SucceedsAsync(User(SecondsAgo(-300)))).Should().BeFalse();
    }

    [Fact]
    public async Task ARecentSignIn_WithoutTheSecondFactor_IsStillRefused()
    {
        (await SucceedsAsync(User(SecondsAgo(10), acr: "1"))).Should().BeFalse();
    }

    [Fact]
    public async Task WhenStepUpIsNotEnforced_NothingIsRequired()
    {
        (await SucceedsAsync(User(null, acr: "0"), enforced: false)).Should().BeTrue();
    }

    [Fact]
    public async Task TheConsoleHost_IgnoresTheStepUpSwitch()
    {
        (await SucceedsAsync(User(null, acr: "0"), enforced: false, HostSurface.Console)).Should().BeFalse();
    }

    [Fact]
    public async Task RequirementWithoutAgeLimit_IgnoresAuthTime()
    {
        var handler = new StepUpAuthorizationHandler(new ConfigurationBuilder().Build(), new HostIdentity(HostSurface.Marketplace), new FixedClock(Now));
        var context = new AuthorizationHandlerContext([new StepUpRequirement(2)], User(null), resource: null);

        await handler.HandleAsync(context);

        context.HasSucceeded.Should().BeTrue();
    }

    [Fact]
    public async Task ThePolicy_CarriesTheAgeLimit()
    {
        var provider = new PermissionAuthorizationPolicyProvider(Options.Create(new AuthorizationOptions()));

        AuthorizationPolicy? policy = await provider.GetPolicyAsync(StepUpPolicies.RecentSensitiveAction);

        StepUpRequirement requirement = policy!.Requirements.OfType<StepUpRequirement>().Single();
        requirement.MinimumLoa.Should().Be(StepUpPolicies.SensitiveActionLoa);
        requirement.MaxAgeSeconds.Should().Be(StepUpPolicies.RecentAuthenticationSeconds);
    }

    [Fact]
    public async Task TheChallenge_TellsTheClientWhatToAskFor()
    {
        var context = new DefaultHttpContext { User = User(SecondsAgo(7200)) };
        AuthorizationPolicy policy = new AuthorizationPolicyBuilder().AddRequirements(Recent()).Build();
        var failure = AuthorizationFailure.Failed([Recent()]);

        await new StepUpAuthorizationResultHandler().HandleAsync(_ => Task.CompletedTask, context, policy, PolicyAuthorizationResult.Forbid(failure));

        context.Response.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
        string challenge = context.Response.Headers.WWWAuthenticate.ToString();
        challenge.Should().Contain("insufficient_user_authentication").And.Contain("acr_values=\"2\"").And.Contain("max_age=\"900\"");
    }

    [Fact]
    public async Task TheLoaOnlyChallenge_DoesNotDemandAFreshSignIn()
    {
        var context = new DefaultHttpContext { User = User(SecondsAgo(10), acr: "1") };
        AuthorizationPolicy policy = new AuthorizationPolicyBuilder().AddRequirements(new StepUpRequirement(2)).Build();
        var failure = AuthorizationFailure.Failed([new StepUpRequirement(2)]);

        await new StepUpAuthorizationResultHandler().HandleAsync(_ => Task.CompletedTask, context, policy, PolicyAuthorizationResult.Forbid(failure));

        context.Response.Headers.WWWAuthenticate.ToString().Should().NotContain("max_age");
    }
}
