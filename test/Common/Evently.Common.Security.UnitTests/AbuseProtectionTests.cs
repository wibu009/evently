using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Options;

namespace Evently.Common.Security.UnitTests;

public class AbuseProtectionTests
{
    [Fact]
    public async Task Client_ExceedingItsRate_IsRefused_WithRetryAfter_AndNoInternals()
    {
        // Arrange
        await using WebApplication app = await TestApp.StartAsync(TestApp.Config(("Client:PermitLimit", "3"), ("Client:WindowSeconds", "60")));
        HttpClient client = app.GetTestClient();

        // Act
        var statuses = new List<HttpStatusCode>();
        HttpResponseMessage last = null!;
        for (int i = 0; i < 4; i++)
        {
            last = await client.GetAsync("/ok", ip: "203.0.113.10");
            statuses.Add(last.StatusCode);
        }

        // Assert
        statuses.Should().Equal(HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests);
        last.Headers.RetryAfter.Should().NotBeNull();
        last.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        string body = await last.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(body);
        json.RootElement.GetProperty("status").GetInt32().Should().Be(429);
        body.Should().NotContainAny("Exception", "StackTrace", "203.0.113.10", "at Evently");
    }

    [Fact]
    public async Task Clients_AreLimitedIndependently()
    {
        await using WebApplication app = await TestApp.StartAsync(TestApp.Config(("Client:PermitLimit", "2")));
        HttpClient client = app.GetTestClient();

        await client.GetAsync("/ok", ip: "203.0.113.1");
        await client.GetAsync("/ok", ip: "203.0.113.1");
        HttpResponseMessage flooder = await client.GetAsync("/ok", ip: "203.0.113.1");
        HttpResponseMessage other = await client.GetAsync("/ok", ip: "203.0.113.2");

        flooder.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        other.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Ipv6Addresses_OfOneSubscriber_ShareOneLimit()
    {
        // A subscriber owns a whole /64: rotating the lower bits must not buy a fresh allowance.
        await using WebApplication app = await TestApp.StartAsync(TestApp.Config(("Client:PermitLimit", "2")));
        HttpClient client = app.GetTestClient();

        await client.GetAsync("/ok", ip: "2001:db8:1:2::1");
        await client.GetAsync("/ok", ip: "2001:db8:1:2:aaaa:bbbb:cccc:dddd");
        HttpResponseMessage sameSubscriber = await client.GetAsync("/ok", ip: "2001:db8:1:2:1234:5678:9abc:def0");
        HttpResponseMessage otherSubscriber = await client.GetAsync("/ok", ip: "2001:db8:1:3::1");

        sameSubscriber.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        otherSubscriber.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ForwardedHeader_FromAnUntrustedSource_CannotChangeTheClient()
    {
        // The caller is not a trusted proxy, so a fresh X-Forwarded-For on every request must not create fresh clients.
        await using WebApplication app = await TestApp.StartAsync(TestApp.Config(("Client:PermitLimit", "2")));
        HttpClient client = app.GetTestClient();

        await client.GetAsync("/ok", ip: "203.0.113.50", forwardedFor: "198.51.100.1");
        await client.GetAsync("/ok", ip: "203.0.113.50", forwardedFor: "198.51.100.2");
        HttpResponseMessage spoofed = await client.GetAsync("/ok", ip: "203.0.113.50", forwardedFor: "198.51.100.3");

        spoofed.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task ForwardedHeader_FromATrustedProxy_IdentifiesTheRealClient()
    {
        // The gateway (loopback here) vouches for the address it saw, so two real clients stay separate.
        await using WebApplication app = await TestApp.StartAsync(TestApp.Config(("Client:PermitLimit", "1")));
        HttpClient client = app.GetTestClient();

        HttpResponseMessage first = await client.GetAsync("/ok", ip: "127.0.0.1", forwardedFor: "198.51.100.1");
        HttpResponseMessage second = await client.GetAsync("/ok", ip: "127.0.0.1", forwardedFor: "198.51.100.2");
        HttpResponseMessage firstAgain = await client.GetAsync("/ok", ip: "127.0.0.1", forwardedFor: "198.51.100.1");

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        firstAgain.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task RepeatedRejections_BlockTheClient_Escalating_AndExpire()
    {
        // Arrange: 2 requests allowed, 3 rejections start a 120 s block that doubles.
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 12, 2, 12, 0, 0, TimeSpan.Zero));
        await using WebApplication app = await TestApp.StartAsync(
            TestApp.Config(
                ("Client:PermitLimit", "2"),
                ("Client:WindowSeconds", "60"),
                ("Penalty:RejectionsToBlock", "3"),
                ("Penalty:BlockSeconds", "120"),
                ("Penalty:MaxBlockSeconds", "3600")),
            timeProvider: clock);
        HttpClient client = app.GetTestClient();
        const string ip = "203.0.113.77";

        // Act: two allowed, then three rejections trigger the block.
        await client.GetAsync("/ok", ip: ip);
        await client.GetAsync("/ok", ip: ip);
        for (int i = 0; i < 3; i++)
        {
            await client.GetAsync("/ok", ip: ip);
        }

        HttpResponseMessage blocked = await client.GetAsync("/ok", ip: ip);

        // Assert: blocked with the block length as Retry-After (a window rejection would say 60 or less).
        blocked.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        blocked.Headers.RetryAfter!.Delta!.Value.TotalSeconds.Should().BeGreaterThan(100);

        // The block ends; the client is merely rate limited again (Retry-After back within the window).
        clock.Advance(TimeSpan.FromSeconds(121));
        HttpResponseMessage afterBlock = await client.GetAsync("/ok", ip: ip);
        afterBlock.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        afterBlock.Headers.RetryAfter!.Delta!.Value.TotalSeconds.Should().BeLessThanOrEqualTo(60);

        // Coming back and misbehaving again doubles the block.
        for (int i = 0; i < 3; i++)
        {
            await client.GetAsync("/ok", ip: ip);
        }

        HttpResponseMessage second = await client.GetAsync("/ok", ip: ip);
        second.Headers.RetryAfter!.Delta!.Value.TotalSeconds.Should().BeGreaterThan(200);
    }

    [Fact]
    public async Task BlockedClient_DoesNotAffectOthers()
    {
        await using WebApplication app = await TestApp.StartAsync(TestApp.Config(("Client:PermitLimit", "1"), ("Penalty:RejectionsToBlock", "2")));
        HttpClient client = app.GetTestClient();

        for (int i = 0; i < 5; i++)
        {
            await client.GetAsync("/ok", ip: "203.0.113.90");
        }

        HttpResponseMessage victim = await client.GetAsync("/ok", ip: "203.0.113.91");

        victim.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ConcurrentRequests_OfOneClient_AreBounded()
    {
        // Arrange: three slow requests from one client with room for two.
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using WebApplication app = await TestApp.StartAsync(TestApp.Config(("ClientConcurrentRequests", "2")), gate: gate);
        HttpClient client = app.GetTestClient();

        async Task<HttpResponseMessage> GetSlowAsync(string ip) => await client.GetAsync("/slow", ip: ip);

        // Act
        Task<HttpResponseMessage> first = GetSlowAsync("203.0.113.20");
        Task<HttpResponseMessage> second = GetSlowAsync("203.0.113.20");
        await Task.Delay(200);
        HttpResponseMessage third = await client.GetAsync("/slow", ip: "203.0.113.20");
        HttpResponseMessage otherClient = await client.GetAsync("/ok", ip: "203.0.113.21");
        gate.SetResult();

        // Assert
        third.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        otherClient.StatusCode.Should().Be(HttpStatusCode.OK);
        (await first).StatusCode.Should().Be(HttpStatusCode.OK);
        (await second).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task HostUnderLoad_ShedsNewRequests_With503()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using WebApplication app = await TestApp.StartAsync(TestApp.Config(("GlobalConcurrentRequests", "2")), gate: gate);
        HttpClient client = app.GetTestClient();

        async Task<HttpResponseMessage> GetSlowAsync(string ip) => await client.GetAsync("/slow", ip: ip);

        Task<HttpResponseMessage> first = GetSlowAsync("203.0.113.31");
        Task<HttpResponseMessage> second = GetSlowAsync("203.0.113.32");
        await Task.Delay(200);
        HttpResponseMessage shed = await client.GetAsync("/slow", ip: "203.0.113.33");
        gate.SetResult();
        await Task.WhenAll(first, second);

        shed.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        shed.Headers.RetryAfter.Should().NotBeNull();
    }

    [Fact]
    public async Task NamedPolicy_IsPerUser_NotPerAddress()
    {
        // Two signed-in users behind one address, plus an anonymous caller from it, all get their own allowance.
        await using WebApplication app = await TestApp.StartAsync(TestApp.Config(("Sensitive:PermitLimit", "2")));
        HttpClient client = app.GetTestClient();

        await client.GetAsync("/sensitive", ip: "203.0.113.40", user: "alice");
        await client.GetAsync("/sensitive", ip: "203.0.113.40", user: "alice");
        HttpResponseMessage aliceOver = await client.GetAsync("/sensitive", ip: "203.0.113.40", user: "alice");
        HttpResponseMessage bob = await client.GetAsync("/sensitive", ip: "203.0.113.40", user: "bob");
        HttpResponseMessage anonymous = await client.GetAsync("/sensitive", ip: "203.0.113.40");

        aliceOver.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        bob.StatusCode.Should().Be(HttpStatusCode.OK);
        anonymous.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AUser_CannotEscapeItsLimit_ByChangingAddress()
    {
        await using WebApplication app = await TestApp.StartAsync(TestApp.Config(("Sensitive:PermitLimit", "2")));
        HttpClient client = app.GetTestClient();

        await client.GetAsync("/sensitive", ip: "203.0.113.41", user: "mallory");
        await client.GetAsync("/sensitive", ip: "203.0.113.42", user: "mallory");
        HttpResponseMessage third = await client.GetAsync("/sensitive", ip: "203.0.113.43", user: "mallory");

        third.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task UserLimit_AppliesToAllEndpoints_OfASignedInUser()
    {
        await using WebApplication app = await TestApp.StartAsync(TestApp.Config(("User:PermitLimit", "2")));
        HttpClient client = app.GetTestClient();

        await client.GetAsync("/ok", ip: "203.0.113.45", user: "carol");
        await client.GetAsync("/ok", ip: "203.0.113.45", user: "carol");
        HttpResponseMessage over = await client.GetAsync("/ok", ip: "203.0.113.45", user: "carol");
        HttpResponseMessage anonymousNeighbour = await client.GetAsync("/ok", ip: "203.0.113.45");

        over.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        anonymousNeighbour.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Probes_AreNeverLimited()
    {
        await using WebApplication app = await TestApp.StartAsync(TestApp.Config(("Client:PermitLimit", "1")));
        HttpClient client = app.GetTestClient();

        var statuses = new List<HttpStatusCode>();
        for (int i = 0; i < 5; i++)
        {
            statuses.Add((await client.GetAsync("/alive", ip: "203.0.113.60")).StatusCode);
        }

        statuses.Should().OnlyContain(s => s == HttpStatusCode.OK);
    }

    [Fact]
    public async Task Refusal_IsReadableByTheConfiguredFrontEnds_Only()
    {
        // Production: the browser may read the 429 (so the app can say "slow down") only for a configured origin.
        await using WebApplication app = await TestApp.StartAsync(
            TestApp.Config(("Client:PermitLimit", "1")) .WithProductionSafeDefaults(),
            environment: "Production");
        HttpClient client = app.GetTestClient();

        await client.GetAsync("/ok", ip: "203.0.113.70");
        HttpResponseMessage allowed = await client.GetAsync("/ok", ip: "203.0.113.70", origin: "https://studio.example.test");
        HttpResponseMessage unknown = await client.GetAsync("/ok", ip: "203.0.113.70", origin: "https://evil.example");

        allowed.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        allowed.Headers.GetValues("Access-Control-Allow-Origin").Should().Equal("https://studio.example.test");
        unknown.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        unknown.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }

    [Fact]
    public async Task Disabled_InDevelopment_AppliesNoLimits()
    {
        await using WebApplication app = await TestApp.StartAsync(TestApp.Config(("Enabled", "false"), ("Client:PermitLimit", "1")));
        HttpClient client = app.GetTestClient();

        HttpResponseMessage first = await client.GetAsync("/ok", ip: "203.0.113.80");
        HttpResponseMessage second = await client.GetAsync("/ok", ip: "203.0.113.80");

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Startup_Refuses_ProtectionDisabled_OutsideDevelopment()
    {
        Func<Task> start = () => TestApp.StartAsync(TestApp.Config(("Enabled", "false")).WithProductionSafeDefaults(), environment: "Production");

        (await start.Should().ThrowAsync<OptionsValidationException>()).WithMessage("*Enabled must be true*");
    }

    [Fact]
    public async Task Startup_Refuses_AServiceWithoutTrustedProxies_OutsideDevelopment()
    {
        // Without a trusted proxy every client would look like the gateway: one flood would lock everyone out.
        Func<Task> start = () => TestApp.StartAsync(TestApp.Config(("Role", "Service")), environment: "Production");

        (await start.Should().ThrowAsync<OptionsValidationException>()).WithMessage("*KnownNetworks*");
    }

    [Fact]
    public async Task Startup_Refuses_TrustingTheWholeInternet_OutsideDevelopment()
    {
        Dictionary<string, string?> config = TestApp.Config();
        config["ForwardedHeaders:KnownNetworks:0"] = "0.0.0.0/0";

        Func<Task> start = () => TestApp.StartAsync(config, environment: "Production");

        (await start.Should().ThrowAsync<OptionsValidationException>()).WithMessage("*whole internet*");
    }

    [Fact]
    public async Task Startup_Refuses_NonsenseLimits()
    {
        Func<Task> start = () => TestApp.StartAsync(TestApp.Config(("Client:PermitLimit", "0")));

        (await start.Should().ThrowAsync<OptionsValidationException>()).WithMessage("*Client*");
    }

    [Fact]
    public async Task Startup_Accepts_AnEdgeWithoutAProxy_OutsideDevelopment()
    {
        // The public gateway sees real sockets: no forwarded headers to trust.
        await using WebApplication app = await TestApp.StartAsync(TestApp.Config(("Role", "Edge")), environment: "Production");

        app.Should().NotBeNull();
    }
}

internal static class ConfigExtensions
{
    /// <summary>A production-like setup that passes validation: a trusted gateway network and one allowed front end.</summary>
    public static Dictionary<string, string?> WithProductionSafeDefaults(this Dictionary<string, string?> config)
    {
        config["ForwardedHeaders:KnownNetworks:0"] = "10.0.0.0/8";
        config["Cors:AllowedOrigins:0"] = "https://studio.example.test";

        return config;
    }
}
