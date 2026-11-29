using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.EnvironmentVariables;
using Testcontainers.Keycloak;
using Testcontainers.MongoDb;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Testcontainers.Redis;

namespace Evently.Modules.Users.IntegrationTests.Abstractions;

#pragma warning disable CA1515
public class IntegrationTestWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
#pragma warning restore CA1515
{
    static IntegrationTestWebAppFactory()
    {
        // Ryuk (the Testcontainers resource reaper) is a convenience, not a requirement:
        // xUnit disposes the containers itself, and skipping it lets test runs work even
        // when the container registry is unreachable (offline / firewalled machines).
        Environment.SetEnvironmentVariable("TESTCONTAINERS_RYUK_DISABLED", "true");
    }

    private readonly PostgreSqlContainer _postgreSqlContainer = new PostgreSqlBuilder()
        .WithImage("postgres:17.5")
        .WithDatabase("evently")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();
    private readonly MongoDbContainer _mongoDbContainer = new MongoDbBuilder()
        .WithImage("mongo:8.2")
        .WithUsername("admin")
        .WithPassword("admin")
        .Build();
    private readonly RedisContainer _redisContainer = new RedisBuilder()
        .WithImage("redis:8.0.2")
        .Build();
    private readonly KeycloakContainer _keycloakContainer = new KeycloakBuilder()
        .WithImage("quay.io/keycloak/keycloak:26.4.0")
        .WithResourceMapping(
            new FileInfo(Path.Combine(
                Directory.GetCurrentDirectory(),
                "..",
                "..",
                "..",
                "..",
                "..", 
                "..",
                "..", 
                ".files", 
                "evently-realm-export.json"
            )),
            new FileInfo("/opt/keycloak/data/import/realm.json"))
        .WithCommand("--import-realm")
        .Build();
    private readonly RabbitMqContainer _rabbitMqContainer = new RabbitMqBuilder()
        .WithImage("rabbitmq:4.1.3-management-alpine")
        .WithUsername("guest")
        .WithPassword("guest")
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            EnvironmentVariablesConfigurationSource? environmentSource = configBuilder.Sources.OfType<EnvironmentVariablesConfigurationSource>().FirstOrDefault();
            if (environmentSource != null)
            {
                configBuilder.Sources.Remove(environmentSource);
            }
            configBuilder.AddEnvironmentVariables();

            // Keep the development sample data seeder out of the test databases.
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SampleData:Enabled"] = "false"
            });
        });
        
        string keyCloakAddress = _keycloakContainer.GetBaseAddress();
        string keyCloakRealmUrl = $"{keyCloakAddress}realms/evently";
        Environment.SetEnvironmentVariable("Authentication:MetadataAddress", $"{keyCloakRealmUrl}/.well-known/openid-configuration");
        Environment.SetEnvironmentVariable("Authentication:TokenValidationParameters:ValidIssuers", keyCloakRealmUrl);
        // Test tokens come from direct grants that never carry an `acr` claim, so
        // LoA step-up enforcement is disabled for test runs (unit tests cover the policy).
        Environment.SetEnvironmentVariable("Authentication:StepUp:Enforced", "false");
        Environment.SetEnvironmentVariable("Authentication:EnforceClientApps", "false");
        Environment.SetEnvironmentVariable("Users:KeyCloak:AdminUrl", $"{keyCloakAddress}admin/realms/evently/");
        Environment.SetEnvironmentVariable("Users:KeyCloak:TokenUrl", $"{keyCloakRealmUrl}/protocol/openid-connect/token");
        Environment.SetEnvironmentVariable("ConnectionStrings:writedb", _postgreSqlContainer.GetConnectionString());
        Environment.SetEnvironmentVariable("ConnectionStrings:readdatabase", _mongoDbContainer.GetConnectionString());
        Environment.SetEnvironmentVariable("ConnectionStrings:cache", _redisContainer.GetConnectionString());
        Environment.SetEnvironmentVariable("ConnectionStrings:queue", _rabbitMqContainer.GetConnectionString());
    }

    public async Task InitializeAsync()
    {
        await _postgreSqlContainer.StartAsync();
        await _mongoDbContainer.StartAsync();
        await _redisContainer.StartAsync();
        await _keycloakContainer.StartAsync();
        await KeycloakTestRealm.AllowDirectGrantsAsync(_keycloakContainer.GetBaseAddress());
        await _rabbitMqContainer.StartAsync();
    }

    public new async Task DisposeAsync()
    {
        await _postgreSqlContainer.StopAsync();
        await _mongoDbContainer.StopAsync();
        await _redisContainer.StopAsync();
        await _keycloakContainer.StopAsync();
        await _rabbitMqContainer.StopAsync();
    }
}
