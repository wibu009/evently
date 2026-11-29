using System.Security.Claims;
using System.Security.Cryptography;
using Evently.Common.Application.Authorization;
using Evently.Common.Infrastructure.Authentication;
using Evently.Common.Infrastructure.Authorization;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Evently.Common.Infrastructure.UnitTests.Authorization;

/// <summary>
/// Regression: the API read `acr` and `email` by their JWT names, but JwtBearer renames them on the way in.
/// Every LoA 2 request was challenged (the Studio and Console looped through sign-in forever) and users were
/// provisioned without an email. These tests build the principal exactly the way JwtBearer does.
/// </summary>
public sealed class RealTokenClaimsTests
{
    private static async Task<ClaimsPrincipal> PrincipalFromKeycloakStyleTokenAsync(string acr)
    {
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa);
        var handler = new JsonWebTokenHandler { MapInboundClaims = true };

        string token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "http://localhost:18080/realms/evently",
            Audience = "account",
            Claims = new Dictionary<string, object>
            {
                ["sub"] = "b1e9cd9c-817c-4f76-a4ce-f46412afe036",
                ["azp"] = AppClients.Console,
                ["acr"] = acr,
                ["email"] = "admin@evently.local",
                ["email_verified"] = true,
                ["given_name"] = "Ada",
                ["family_name"] = "Admin"
            },
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256)
        });

        TokenValidationResult result = await handler.ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = "http://localhost:18080/realms/evently",
            ValidAudience = "account",
            IssuerSigningKey = key
        });

        result.IsValid.Should().BeTrue();
        return new ClaimsPrincipal(result.ClaimsIdentity);
    }

    [Fact]
    public async Task StepUp_ReadsTheLevel_FromAMappedToken()
    {
        ClaimsPrincipal user = await PrincipalFromKeycloakStyleTokenAsync("2");

        user.FindFirstValue("acr").Should().BeNull("JwtBearer renames acr; this is what broke the lookup");
        StepUpAuthorizationHandler.HasRequiredLoa(user, new StepUpRequirement(StepUpPolicies.SensitiveActionLoa))
            .Should().BeTrue();
    }

    [Fact]
    public async Task IdentityClaims_AreFound_FromAMappedToken()
    {
        ClaimsPrincipal user = await PrincipalFromKeycloakStyleTokenAsync("2");

        user.FindTokenClaim("email").Should().Be("admin@evently.local");
        user.FindTokenClaim("given_name").Should().Be("Ada");
        user.FindTokenClaim("family_name").Should().Be("Admin");
        user.FindTokenClaim("email_verified").Should().Be("true");
        user.FindTokenClaim("azp").Should().Be(AppClients.Console);
        user.GetIdentityId().Should().Be("b1e9cd9c-817c-4f76-a4ce-f46412afe036");
    }

    [Fact]
    public async Task WrongAppOrRole_IsForbidden_NotAStepUpChallenge()
    {
        // A step-up challenge for a failure that re-authenticating cannot fix sends the SPA round sign-in forever.
        var context = new DefaultHttpContext
        {
            User = await PrincipalFromKeycloakStyleTokenAsync("2"),
            RequestServices = new ServiceCollection().AddSingleton<IAuthenticationService, ForbidOnlyAuthenticationService>().BuildServiceProvider()
        };
        AuthorizationPolicy policy = new AuthorizationPolicyBuilder()
            .AddRequirements(new ClientAppRequirement(ClientApp.Console), new StepUpRequirement(2))
            .Build();
        var failure = AuthorizationFailure.Failed([new ClientAppRequirement(ClientApp.Console)]);

        await new StepUpAuthorizationResultHandler().HandleAsync(_ => Task.CompletedTask, context, policy, PolicyAuthorizationResult.Forbid(failure));

        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task MissingSecondFactor_IsAStepUpChallenge()
    {
        var context = new DefaultHttpContext { User = await PrincipalFromKeycloakStyleTokenAsync("1") };
        AuthorizationPolicy policy = new AuthorizationPolicyBuilder().AddRequirements(new StepUpRequirement(2)).Build();
        var failure = AuthorizationFailure.Failed([new StepUpRequirement(2)]);

        await new StepUpAuthorizationResultHandler().HandleAsync(_ => Task.CompletedTask, context, policy, PolicyAuthorizationResult.Forbid(failure));

        context.Response.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
        context.Response.Headers.WWWAuthenticate.ToString().Should().Contain("insufficient_user_authentication");
    }

    private sealed class ForbidOnlyAuthenticationService : IAuthenticationService
    {
        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) => Task.FromResult(AuthenticateResult.NoResult());

        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties) => Task.CompletedTask;

        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
    }
}
