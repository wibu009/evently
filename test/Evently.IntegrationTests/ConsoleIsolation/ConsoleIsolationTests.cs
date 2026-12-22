using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Evently.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.IntegrationTests.ConsoleIsolation;

/// <summary>The marketplace side knows nothing of the staff side: no route, no client, no shared realm.</summary>
[Collection(nameof(DistributedIntegrationTestCollection))]
public class ConsoleIsolationTests(DistributedIntegrationTestFixture fixture) : DistributedIntegrationTest(fixture)
{
    private readonly DistributedIntegrationTestFixture _fixture = fixture;

    [Fact]
    public async Task PublicHosts_HaveNoStaffRoutes()
    {
        foreach ((IServiceProvider services, HttpClient client) in new[]
                 {
                     (_fixture.EventlyFactory.Services, _fixture.EventlyFactory.CreateClient()),
                     (_fixture.TicketingFactory.Services, _fixture.TicketingFactory.CreateClient())
                 })
        {
            using (client)
            {
                var routes = services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
                    .Select(e => e.RoutePattern.RawText!.TrimStart('/'))
                    .ToList();
                routes.Should().NotBeEmpty();
                routes.Should().NotContain(r => r.StartsWith("console", StringComparison.OrdinalIgnoreCase));

                foreach (string path in new[] { "console/organizations", "console/reports", "console/fee-statements", "console/security/me" })
                {
                    (await client.GetAsync(new Uri(path, UriKind.Relative))).StatusCode.Should().Be(HttpStatusCode.NotFound);
                }
            }
        }
    }

    [Fact]
    public async Task TheStaffRealm_IsSeparate_AndClosed()
    {
        string keycloak = _fixture.Environment.KeycloakAddress;
        using HttpClient admin = await KeycloakTestRealm.SignInAsAdminAsync(keycloak);

        JsonElement realm = await admin.GetFromJsonAsync<JsonElement>(new Uri($"{keycloak}admin/realms/evently-staff"));
        realm.GetProperty("registrationAllowed").GetBoolean().Should().BeFalse();
        realm.GetProperty("resetPasswordAllowed").GetBoolean().Should().BeFalse();
        realm.GetProperty("rememberMe").GetBoolean().Should().BeFalse();
        realm.GetProperty("bruteForceProtected").GetBoolean().Should().BeTrue();
        realm.GetProperty("eventsEnabled").GetBoolean().Should().BeTrue();
        realm.GetProperty("adminEventsEnabled").GetBoolean().Should().BeTrue();

        (await EnabledClientsAsync(admin, $"{keycloak}admin/realms/evently-staff/clients"))
            .Should().BeEquivalentTo("evently-console", "broker", "realm-management");
        (await EnabledClientsAsync(admin, $"{keycloak}admin/realms/evently/clients")).Should().NotContain("evently-console");
        (await admin.GetFromJsonAsync<JsonElement>(new Uri($"{keycloak}admin/realms/evently-staff/users"))).GetArrayLength()
            .Should().Be(0, "no account ships with the realm");
    }

    private static async Task<IEnumerable<string>> EnabledClientsAsync(HttpClient admin, string url) =>
        (await admin.GetFromJsonAsync<JsonElement>(new Uri(url))).EnumerateArray()
            .Where(c => c.GetProperty("enabled").GetBoolean())
            .Select(c => c.GetProperty("clientId").GetString()!);
}
