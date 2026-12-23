using System.Net;
using System.Security.Cryptography;
using Evently.Common.Application.Authorization;
using Evently.Common.Infrastructure.Data;
using Evently.Common.Presentation.Endpoints;
using Evently.Console.Api.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

namespace Evently.Console.Api.IntegrationTests;

/// <summary>Who gets into the staff host at all.</summary>
#pragma warning disable CA1515
public sealed class HostBoundaryTests(ConsoleApiFactory factory) : BaseConsoleTest(factory)
#pragma warning restore CA1515
{
    private const string AnyStaffPage = "console/security/me";

    private List<RouteEndpoint> StaffEndpoints() =>
        [.. Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText?.TrimStart('/').StartsWith("console/", StringComparison.Ordinal) == true)];

    [Fact]
    public void EveryStaffEndpoint_RequiresPlatformStaff()
    {
        List<RouteEndpoint> endpoints = StaffEndpoints();

        endpoints.Should().HaveCountGreaterThan(30);
        endpoints.Should().OnlyContain(e => e.Metadata.GetOrderedMetadata<IAuthorizeData>().Any(a => a.Policy == AppPolicies.PlatformAdmin));
        endpoints.Should().OnlyContain(e => e.Metadata.GetMetadata<IAllowAnonymous>() == null);
    }

    [Fact]
    public void ALostRace_IsAnsweredBeforeTheHandlerOfLastResort() =>
        Factory.Services.GetServices<IExceptionHandler>().Select(h => h.GetType().Name)
            .Should().ContainInOrder(nameof(ConcurrencyExceptionHandler), "GlobalExceptionHandler");

    [Fact]
    public void NothingElseIsServed_ButHealthAndDevelopmentDocs()
    {
        IEnumerable<string> others = Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Except(StaffEndpoints())
            .Select(e => e.RoutePattern.RawText!.TrimStart('/'));

        others.Should().OnlyContain(r =>
            r.StartsWith("health", StringComparison.Ordinal) || r.StartsWith("alive", StringComparison.Ordinal) ||
            r.StartsWith("openapi", StringComparison.Ordinal) || r.StartsWith("scalar", StringComparison.Ordinal));
    }

    [Fact]
    public void BackgroundJobs_AreLeftToTheHostsThatOwnTheModules() =>
        Factory.Services.GetServices<IHostedService>()
            .Should().NotContain(s => s.GetType().FullName!.StartsWith("Quartz", StringComparison.Ordinal));

    [Fact]
    public void PersonalDataEndpoints_NeedARecentSecondFactor_AndNameTheirResource()
    {
        var marked = StaffEndpoints()
            .Select(e => (Endpoint: e, Access: e.Metadata.GetMetadata<PersonalDataAccessMetadata>()))
            .Where(e => e.Access is not null)
            .ToList();

        marked.Should().HaveCount(6);
        marked.Should().OnlyContain(e => e.Access!.ResourceParameters.Count > 0);
        marked.Select(e => e.Access!.Scope).Should().OnlyHaveUniqueItems();
        marked.Should().OnlyContain(e =>
            e.Endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Any(a => a.Policy == StepUpPolicies.RecentSensitiveAction));

        // A new download or full view cannot be added without the protection.
        StaffEndpoints()
            .Where(e => e.RoutePattern.RawText is { } route &&
                        (route.Contains("evidence", StringComparison.Ordinal) || route.Contains(".csv", StringComparison.Ordinal) ||
                         route.Contains("export", StringComparison.Ordinal) || route.Contains("reveal", StringComparison.Ordinal)))
            .Should().OnlyContain(e => e.Metadata.GetMetadata<PersonalDataAccessMetadata>() != null);
    }

    [Fact]
    public async Task StaffToken_IsAccepted()
    {
        HttpResponseMessage response = await Staff(out _).GetAsync(new Uri(AnyStaffPage, UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task WithoutAToken_NothingAnswers()
    {
        HttpClient client = Anonymous();
        foreach (RouteEndpoint endpoint in StaffEndpoints())
        {
            string method = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods[0];
            string path = endpoint.RoutePattern.RawText!
                .Replace("{id:guid}", Guid.NewGuid().ToString(), StringComparison.Ordinal)
                .Replace("{year:int}", "2026", StringComparison.Ordinal)
                .Replace("{month:int}", "1", StringComparison.Ordinal);
            using var request = new HttpRequestMessage(new HttpMethod(method), new Uri(path, UriKind.Relative));

            HttpResponseMessage response = await client.SendAsync(request);

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized, "{0} {1} is for staff", method, path);
        }
    }

    public static TheoryData<string> ForeignTokens => ["marketplace realm", "shared audience", "studio client", "foreign key"];

    [Theory]
    [MemberData(nameof(ForeignTokens))]
    public async Task TokensThatAreNotTheConsolesOwn_AreRefused(string kind)
    {
        using var foreignKey = RSA.Create(2048);
        TokenSpec staff = new(Guid.NewGuid());
        TokenSpec token = kind switch
        {
            "marketplace realm" => staff with { Issuer = ConsoleApiFactory.MarketplaceIssuer },
            "shared audience" => staff with { Audience = "account" },
            "studio client" => staff with { Client = AppClients.Studio },
            _ => staff with { Key = new RsaSecurityKey(foreignKey) { KeyId = "staff" } }
        };

        HttpResponseMessage response = await Staff(out _, token).GetAsync(new Uri(AnyStaffPage, UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AStaffRealmAccountWithoutTheRole_IsRefused()
    {
        HttpClient client = Staff(out _, new TokenSpec(Guid.NewGuid()) { Roles = ["offline_access"] });

        (await client.GetAsync(new Uri(AnyStaffPage, UriKind.Relative))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("203.0.113.9", null)]
    [InlineData("203.0.113.9", "127.0.0.1")]
    [InlineData("2001:db8::1", null)]
    public async Task ClientsOutsideTheAllowedNetworks_SeeAnEmptyHost(string address, string? forwardedFor)
    {
        HttpClient client = Staff(out _);
        client.DefaultRequestHeaders.Add(ConsoleApiFactory.ClientAddressHeader, address);
        if (forwardedFor is not null)
        {
            client.DefaultRequestHeaders.Add("X-Forwarded-For", forwardedFor);
        }

        (await client.GetAsync(new Uri(AnyStaffPage, UriKind.Relative))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await client.GetAsync(new Uri("health", UriKind.Relative))).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AForwardedClientBehindTheTrustedProxy_IsStillChecked()
    {
        HttpClient client = Staff(out _);
        client.DefaultRequestHeaders.Add(ConsoleApiFactory.ClientAddressHeader, "172.18.0.5");
        client.DefaultRequestHeaders.Add("X-Forwarded-For", "203.0.113.9");

        (await client.GetAsync(new Uri(AnyStaffPage, UriKind.Relative))).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task OnlyTheConsoleOrigin_MayReadAnswers_AndItSeesTheStepUpChallenge()
    {
        HttpClient client = Staff(out _);
        client.DefaultRequestHeaders.Add("Origin", "http://localhost:3002");
        HttpResponseMessage own = await client.GetAsync(new Uri(AnyStaffPage, UriKind.Relative));
        own.Headers.GetValues("Access-Control-Allow-Origin").Should().Equal("http://localhost:3002");
        own.Headers.GetValues("Access-Control-Expose-Headers").Single().Should().Contain("WWW-Authenticate");

        HttpClient studio = Staff(out _);
        studio.DefaultRequestHeaders.Add("Origin", "http://localhost:3001");
        (await studio.GetAsync(new Uri(AnyStaffPage, UriKind.Relative))).Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }
}
