using Testcontainers.Keycloak;
using Testcontainers.MongoDb;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Testcontainers.Redis;

namespace Evently.IntegrationTests.Abstractions;

#pragma warning disable CA1515
public sealed class TestEnvironment : IAsyncLifetime
#pragma warning restore CA1515
{
    static TestEnvironment()
    {
        // Ryuk (the Testcontainers resource reaper) is a convenience, not a requirement:
        // the fixture disposes its containers, and skipping it lets test runs work even
        // when the container registry is unreachable (offline / firewalled machines).
        Environment.SetEnvironmentVariable("TESTCONTAINERS_RYUK_DISABLED", "true");
    }

    private readonly PostgreSqlContainer _postgreSqlContainer = new PostgreSqlBuilder("postgres:17.5")
        .WithDatabase("evently")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();
    private readonly MongoDbContainer _mongoDbContainer = new MongoDbBuilder("mongo:8.2")
        .WithUsername("admin")
        .WithPassword("admin")
        .Build();
    private readonly RedisContainer _redisContainer = new RedisBuilder("redis:8.0.2")
        .Build();
    private readonly KeycloakContainer _keycloakContainer = new KeycloakBuilder("quay.io/keycloak/keycloak:26.4.0")
        .WithResourceMapping(
            new FileInfo(Path.Combine(
                Directory.GetCurrentDirectory(),
                "..","..","..","..","..","infra","keycloak","realm","evently-realm-export.json")),
            new FileInfo("/opt/keycloak/data/import/evently-realm.json"))
        .WithResourceMapping(
            new FileInfo(Path.Combine(
                Directory.GetCurrentDirectory(),
                "..","..","..","..","..","infra","keycloak","realm","evently-staff-realm-export.json")),
            new FileInfo("/opt/keycloak/data/import/evently-staff-realm.json"))
        // The sign-in flows of the realm use providers of this jar.
        .WithResourceMapping(
            new FileInfo(Path.Combine(
                Directory.GetCurrentDirectory(),
                "..","..","..","..","..","infra","keycloak","providers","evently-keycloak-extension.jar")),
            new FileInfo("/opt/keycloak/providers/evently-keycloak-extension.jar"))
        .WithCommand("--import-realm")
        .Build();
    private readonly RabbitMqContainer _rabbitMqContainer = new RabbitMqBuilder("rabbitmq:4.1.3-management-alpine")
        .WithUsername("guest")
        .WithPassword("guest")
        .Build();

    private string? _keycloakAddress;

    public string KeycloakAddress => _keycloakAddress ?? throw new InvalidOperationException("Keycloak is not started");

    public async Task InitializeAsync()
    {
        await _postgreSqlContainer.StartAsync();
        await _mongoDbContainer.StartAsync();
        await _redisContainer.StartAsync();
        await _keycloakContainer.StartAsync();
        _keycloakAddress ??= _keycloakContainer.GetBaseAddress();
        await KeycloakTestRealm.AllowDirectGrantsAsync(_keycloakAddress);
        await _rabbitMqContainer.StartAsync();
        
        // Common environment variables used by both services.
        string keycloakAddress = _keycloakAddress;
        string realmUrl = $"{keycloakAddress}realms/evently";
        Environment.SetEnvironmentVariable("Authentication:MetadataAddress", $"{realmUrl}/.well-known/openid-configuration");
        Environment.SetEnvironmentVariable("Authentication:TokenValidationParameters:ValidIssuers", realmUrl);
        // Test tokens come from direct grants that never carry an `acr` claim, so
        // LoA step-up enforcement is disabled for test runs (unit tests cover the policy).
        Environment.SetEnvironmentVariable("Authentication:StepUp:Enforced", "false");
        Environment.SetEnvironmentVariable("Authentication:EnforceClientApps", "false");
        Environment.SetEnvironmentVariable("Users:KeyCloak:AdminUrl", $"{keycloakAddress}admin/realms/evently/");
        Environment.SetEnvironmentVariable("Users:KeyCloak:TokenUrl", $"{realmUrl}/protocol/openid-connect/token");
        Environment.SetEnvironmentVariable("ConnectionStrings:writedb", _postgreSqlContainer.GetConnectionString());
        Environment.SetEnvironmentVariable("ConnectionStrings:readdatabase", _mongoDbContainer.GetConnectionString());
        Environment.SetEnvironmentVariable("ConnectionStrings:cache", _redisContainer.GetConnectionString());
        Environment.SetEnvironmentVariable("ConnectionStrings:queue", _rabbitMqContainer.GetConnectionString());
        
        // Outbox/Inbox poll intervals
        foreach (string module in new[]{ "Users","Organizations","Events","Ticketing","Payments","Attendance" })
        {
            Environment.SetEnvironmentVariable($"{module}:Outbox:IntervalInSeconds", "5");
            Environment.SetEnvironmentVariable($"{module}:InBox:IntervalInSeconds", "5");
        }
    }

    public async Task DisposeAsync()
    {
        await _rabbitMqContainer.DisposeAsync();
        await _keycloakContainer.DisposeAsync();
        await _redisContainer.DisposeAsync();
        await _mongoDbContainer.DisposeAsync();
        await _postgreSqlContainer.DisposeAsync();
    }
}
