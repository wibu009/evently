using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;

namespace Evently.Common.Security.UnitTests;

public class SecurityHeadersTests
{
    [Fact]
    public async Task Responses_CarryTheBaselineHeaders()
    {
        await using WebApplication app = await TestApp.StartAsync(TestApp.Config(), securityHeaders: true);

        HttpResponseMessage response = await app.GetTestClient().GetAsync("/ok", ip: "203.0.113.1");

        response.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
        response.Headers.GetValues("X-Frame-Options").Should().Equal("DENY");
        response.Headers.GetValues("Referrer-Policy").Should().Equal("no-referrer");
        response.Headers.Contains("Permissions-Policy").Should().BeTrue();
    }

    [Fact]
    public async Task RestrictiveCsp_IsSent_OutsideDevelopment_Only()
    {
        Dictionary<string, string?> production = TestApp.Config();
        production["ForwardedHeaders:KnownProxies:0"] = "127.0.0.1";

        await using WebApplication prod = await TestApp.StartAsync(production, environment: "Production", securityHeaders: true);
        await using WebApplication dev = await TestApp.StartAsync(TestApp.Config(), securityHeaders: true);

        HttpResponseMessage inProduction = await prod.GetTestClient().GetAsync("/ok", ip: "203.0.113.1");
        HttpResponseMessage inDevelopment = await dev.GetTestClient().GetAsync("/ok", ip: "203.0.113.1");

        inProduction.Headers.GetValues("Content-Security-Policy").Should().Equal("default-src 'none'; frame-ancestors 'none'");
        inDevelopment.Headers.Contains("Content-Security-Policy").Should().BeFalse();
    }

    [Fact]
    public async Task ExistingHeaders_AreNotOverwritten()
    {
        await using WebApplication app = await TestApp.StartAsync(TestApp.Config(), securityHeaders: true);

        HttpResponseMessage response = await app.GetTestClient().GetAsync("/framed", ip: "203.0.113.1", authorization: "Bearer test");

        response.Headers.GetValues("X-Frame-Options").Should().Equal("SAMEORIGIN");
        response.Headers.CacheControl!.ToString().Should().Be("public, max-age=60");
    }

    [Fact]
    public async Task AuthenticatedResponses_AreNotCached()
    {
        await using WebApplication app = await TestApp.StartAsync(TestApp.Config(), securityHeaders: true);
        HttpClient client = app.GetTestClient();

        HttpResponseMessage signedIn = await client.GetAsync("/ok", ip: "203.0.113.1", authorization: "Bearer test");
        HttpResponseMessage anonymous = await client.GetAsync("/ok", ip: "203.0.113.2");

        signedIn.Headers.CacheControl!.NoStore.Should().BeTrue();
        anonymous.Headers.CacheControl.Should().BeNull();
    }

    [Fact]
    public async Task Hsts_IsSent_OverHttpsOnly()
    {
        await using WebApplication app = await TestApp.StartAsync(TestApp.Config(), securityHeaders: true);

        using HttpClient secure = app.GetTestClient();
        secure.BaseAddress = new Uri("https://localhost");
        HttpResponseMessage https = await secure.GetAsync("/ok", ip: "203.0.113.1");
        HttpResponseMessage http = await app.GetTestClient().GetAsync("/ok", ip: "203.0.113.2");

        https.Headers.GetValues("Strict-Transport-Security").Single().Should().StartWith("max-age=");
        http.Headers.Contains("Strict-Transport-Security").Should().BeFalse();
    }

    [Fact]
    public async Task RefusalFromTheAbuseGuard_AlsoCarriesTheHeaders()
    {
        await using WebApplication app = await TestApp.StartAsync(TestApp.Config(("Client:PermitLimit", "1")), securityHeaders: true);
        HttpClient client = app.GetTestClient();

        await client.GetAsync("/ok", ip: "203.0.113.5");
        HttpResponseMessage refused = await client.GetAsync("/ok", ip: "203.0.113.5");

        refused.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        refused.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
    }
}
