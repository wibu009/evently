// Evently distributed application definition.
//
// Run the whole system (APIs, gateway, web UI, and all infrastructure) with:
//     dotnet run --project src/Aspire/Evently.AppHost
// and open the Aspire dashboard it prints for unified logs, traces, and health.
//
// Addressing strategy: only Keycloak keeps a fixed host port (18080) because
// browsers, JWT issuers, and the web .env all address it by URL. Everything
// else uses dynamic ports resolved through endpoint references below, so the
// AppHost never fights over ports and never depends on container hostnames.

using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;

IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);

// Keycloak ships its realm and theme provider under infra/keycloak at the repository root.
string keycloakDir = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", "..", "..", "infra", "keycloak"));

const string KeycloakRealm = "http://localhost:18080/realms/evently";
const string KeycloakStaffRealm = "http://localhost:18080/realms/evently-staff";

// ---------------------------------------------------------------------------
// Infrastructure
// ---------------------------------------------------------------------------

IResourceBuilder<ParameterResource> postgresPassword =
    builder.AddParameter("postgres-password", "postgres", secret: true);

IResourceBuilder<PostgresServerResource> postgres =
    builder
        .AddPostgres("postgres", password: postgresPassword)
        .WithImage("postgres", "17.5")
        .WithDataVolume();

// Single shared database (per-module schemas), like docker-compose.
IResourceBuilder<PostgresDatabaseResource> writeDb = postgres.AddDatabase("writedb", "evently");

IResourceBuilder<MongoDBServerResource> mongo = builder
    .AddMongoDB(
        "readdatabase",
        userName: builder.AddParameter("mongo-username", "admin"),
        password: builder.AddParameter("mongo-password", "admin", secret: true))
    .WithImage("mongo", "8.2")
    .WithDataVolume();

IResourceBuilder<RedisResource> cache = builder
    .AddRedis("cache")
    .WithImage("redis", "8.0.2")
    .WithDataVolume();

IResourceBuilder<RabbitMQServerResource> queue = builder
    .AddRabbitMQ(
        "queue",
        userName: builder.AddParameter("rabbit-username", "guest"),
        password: builder.AddParameter("rabbit-password", "guest", secret: true))
    .WithImage("rabbitmq", "4.1.3-management-alpine")
    .WithDataVolume()
    // The -management-alpine image already ships the plugin; WithManagementPlugin
    // rejects non-default tags, so the UI port is published explicitly instead.
    .WithHttpEndpoint(targetPort: 15672, name: "management");

IResourceBuilder<ContainerResource> keycloak = builder
    .AddContainer("keycloak", "quay.io/keycloak/keycloak", "26.4.0")
    .WithHttpEndpoint(port: 18080, targetPort: 8080, name: "http")
    .WithHttpEndpoint(targetPort: 9000, name: "management")
    .WithEnvironment("KEYCLOAK_ADMIN", "admin")
    .WithEnvironment("KEYCLOAK_ADMIN_PASSWORD", "admin")
    .WithEnvironment("KC_HEALTH_ENABLED", "true")
    .WithEnvironment("KC_METRICS_ENABLED", "true")
    // The address people use: the links in Keycloak's emails must not depend on which service asked for the email.
    .WithEnvironment("KC_HOSTNAME", "http://localhost:18080")
    .WithEnvironment("KC_HOSTNAME_BACKCHANNEL_DYNAMIC", "true")
    .WithBindMount(Path.Combine(keycloakDir, "realm"), "/opt/keycloak/data/import")
    .WithBindMount(
        Path.Combine(keycloakDir, "providers", "evently-keycloak-theme.jar"),
        "/opt/keycloak/providers/evently-keycloak-theme.jar")
    .WithBindMount(
        Path.Combine(keycloakDir, "providers", "evently-keycloak-extension.jar"),
        "/opt/keycloak/providers/evently-keycloak-extension.jar")
    .WithVolume("evently-keycloak-data", "/opt/keycloak/data")
    .WithArgs("start-dev", "--import-realm")
    // Health-check the management port so WaitFor(keycloak) blocks until the IdP
    // actually serves HTTP — user seeding at API startup needs it fully ready.
    .WithHttpHealthCheck("/health/", endpointName: "management");

IResourceBuilder<ContainerResource> seq = builder
    .AddContainer("seq", "datalust/seq", "2025.1")
    .WithHttpEndpoint(name: "http", targetPort: 80)
    .WithHttpEndpoint(targetPort: 5341, name: "ingestion")
    .WithEnvironment("ACCEPT_EULA", "Y");

// Payments: the fake gateway by default. For Stripe test mode, set the values once with
//   dotnet user-secrets set "Parameters:payments-provider" "Stripe"
//   dotnet user-secrets set "Parameters:stripe-secret-key" "sk_test_..."
//   dotnet user-secrets set "Parameters:stripe-publishable-key" "pk_test_..."
//   dotnet user-secrets set "Parameters:stripe-webhook-secret" "whsec_..."   (optional locally)
IResourceBuilder<ParameterResource> paymentsProvider = builder.AddParameter("payments-provider", "Fake");

// Jaeger is intentionally not hosted here: OpenTelemetry exporters in the APIs
// automatically target the Aspire dashboard, which replaces Jaeger for traces.
// (docker-compose still runs Jaeger for the container workflow.)

// Development inbox (Keycloak verification emails, transfer notices): UI http://localhost:8025.
builder
    .AddContainer("mailpit", "axllent/mailpit", "v1.21.0")
    // The host name in the realm exports, shared with docker-compose.
    .WithContainerNetworkAlias("evently.mailpit")
    .WithHttpEndpoint(port: 8025, targetPort: 8025, name: "http")
    .WithEndpoint(port: 1025, targetPort: 1025, name: "smtp");

// ---------------------------------------------------------------------------
// Applications
// ---------------------------------------------------------------------------

EndpointReference keycloakHttp = keycloak.GetEndpoint("http");
EndpointReference keycloakManagement = keycloak.GetEndpoint("management");
EndpointReference seqIngestion = seq.GetEndpoint("ingestion");

IResourceBuilder<DotnetProjectResource> api = builder
    .AddDotnetProject("evently-api", "../../API/Evently.Api/Evently.Api.csproj")
    .WithReference(writeDb)
    .WithReference(mongo)
    .WithReference(cache)
    .WithReference(queue)
    .WaitFor(writeDb)
    .WaitFor(keycloak)
    .WaitFor(mongo)
    .WaitFor(cache)
    .WaitFor(queue)
    .WithEnvironment("Users__KeyCloak__AdminUrl", ReferenceExpression.Create($"{keycloakHttp}/admin/realms/evently/"))
    .WithEnvironment("Users__KeyCloak__TokenUrl", ReferenceExpression.Create($"{keycloakHttp}/realms/evently/protocol/openid-connect/token"))
    .WithEnvironment("Authentication__MetadataAddress", ReferenceExpression.Create($"{keycloakHttp}/realms/evently/.well-known/openid-configuration"))
    .WithEnvironment("Authentication__TokenValidationParameters__ValidIssuers__0", ReferenceExpression.Create($"{keycloakHttp}/realms/evently"))
    .WithEnvironment("Authentication__TokenValidationParameters__ValidIssuers__1", "http://localhost:18080/realms/evently")
    .WithEnvironment("Authentication__AuthorizedParty", "evently-public-client")
    .WithEnvironment("KeyCloak__HealthUrl", ReferenceExpression.Create($"{keycloakManagement}/health/"))
    .WithEnvironment("Email__Smtp__Host", "localhost")
    .WithEnvironment("Email__Smtp__Port", "1025")
    // Local development only: the AI agent account (public credentials). Never enable on a shared host.
    .WithEnvironment("SampleData__AiAgentAccounts", "true")
    .WithEnvironment("Serilog__WriteTo__1__Args__serverUrl", seqIngestion);

IResourceBuilder<DotnetProjectResource> paymentsApi = builder
    .AddDotnetProject("evently-payments-api", "../../API/Evently.Payments.Api/Evently.Payments.Api.csproj")
    .WithReference(writeDb)
    .WithReference(mongo)
    .WithReference(cache)
    .WithReference(queue)
    .WaitFor(writeDb)
    .WaitFor(keycloak)
    .WaitFor(mongo)
    .WaitFor(cache)
    .WaitFor(queue)
    .WithEnvironment("Authentication__MetadataAddress", ReferenceExpression.Create($"{keycloakHttp}/realms/evently/.well-known/openid-configuration"))
    .WithEnvironment("Authentication__TokenValidationParameters__ValidIssuers__0", ReferenceExpression.Create($"{keycloakHttp}/realms/evently"))
    .WithEnvironment("Authentication__TokenValidationParameters__ValidIssuers__1", "http://localhost:18080/realms/evently")
    .WithEnvironment("Authentication__AuthorizedParty", "evently-public-client")
    .WithEnvironment("KeyCloak__HealthUrl", ReferenceExpression.Create($"{keycloakManagement}/health/"))
    .WithEnvironment("Serilog__WriteTo__1__Args__serverUrl", seqIngestion)
    .WithEnvironment("Email__Smtp__Host", "localhost")
    .WithEnvironment("Email__Smtp__Port", "1025")
    .WithEnvironment("Payments__Provider", paymentsProvider)
    .WithEnvironment("Payments__StorefrontUrl", "http://localhost:5173")
    .WithEnvironment("Payments__StudioUrl", "http://localhost:5174");

// A resource waits for ever on a parameter without a value, so the Stripe ones exist only when they are used.
if (string.Equals(builder.Configuration["Parameters:payments-provider"], "Stripe", StringComparison.OrdinalIgnoreCase))
{
    paymentsApi
        .WithEnvironment("Payments__Stripe__SecretKey", builder.AddParameter("stripe-secret-key", secret: true))
        .WithEnvironment("Payments__Stripe__PublishableKey", builder.AddParameter("stripe-publishable-key"));

    if (!string.IsNullOrWhiteSpace(builder.Configuration["Parameters:stripe-webhook-secret"]))
    {
        paymentsApi.WithEnvironment("Payments__Stripe__WebhookSecret", builder.AddParameter("stripe-webhook-secret", secret: true));
    }
}

IResourceBuilder<DotnetProjectResource> ticketingApi = builder
    .AddDotnetProject("evently-ticketing-api", "../../API/Evently.Ticketing.Api/Evently.Ticketing.Api.csproj")
    .WithReference(writeDb)
    .WithReference(mongo)
    .WithReference(cache)
    .WithReference(queue)
    .WaitFor(writeDb)
    .WaitFor(keycloak)
    .WaitFor(mongo)
    .WaitFor(cache)
    .WaitFor(queue)
    .WaitFor(paymentsApi)
    .WithEnvironment("Authentication__MetadataAddress", ReferenceExpression.Create($"{keycloakHttp}/realms/evently/.well-known/openid-configuration"))
    .WithEnvironment("Authentication__TokenValidationParameters__ValidIssuers__0", ReferenceExpression.Create($"{keycloakHttp}/realms/evently"))
    .WithEnvironment("Authentication__TokenValidationParameters__ValidIssuers__1", "http://localhost:18080/realms/evently")
    .WithEnvironment("Authentication__AuthorizedParty", "evently-public-client")
    .WithEnvironment("KeyCloak__HealthUrl", ReferenceExpression.Create($"{keycloakManagement}/health/"))
    .WithEnvironment("Serilog__WriteTo__1__Args__serverUrl", seqIngestion)
    .WithEnvironment("Email__Smtp__Host", "localhost")
    .WithEnvironment("Email__Smtp__Port", "1025")
    .WithEnvironment("Ticketing__PaymentsService__BaseUrl", paymentsApi.GetEndpoint("http"))
    .WithEnvironment("Ticketing__PaymentsService__DefaultPlatformProvider", paymentsProvider);

// Staff API: only this host serves console/*, only the Console web app calls it and the gateway does not know it.
IResourceBuilder<DotnetProjectResource> consoleApi = builder
    .AddDotnetProject("evently-console-api", "../../API/Evently.Console.Api/Evently.Console.Api.csproj")
    .WithReference(writeDb)
    .WaitFor(writeDb)
    .WaitFor(keycloak)
    // They own and migrate the schemas this host reads.
    .WaitFor(api)
    .WaitFor(ticketingApi)
    .WithEnvironment("Authentication__MetadataAddress", ReferenceExpression.Create($"{keycloakHttp}/realms/evently-staff/.well-known/openid-configuration"))
    .WithEnvironment("Authentication__TokenValidationParameters__ValidIssuers__0", ReferenceExpression.Create($"{keycloakHttp}/realms/evently-staff"))
    .WithEnvironment("Authentication__TokenValidationParameters__ValidIssuers__1", KeycloakStaffRealm)
    .WithEnvironment("KeyCloak__HealthUrl", ReferenceExpression.Create($"{keycloakManagement}/health/"))
    .WithEnvironment("Email__Smtp__Host", "localhost")
    .WithEnvironment("Email__Smtp__Port", "1025")
    // Local development only: demo staff and AI agent accounts (public credentials). Never enable on a shared host.
    .WithEnvironment("SampleData__StaffAccounts", "true")
    .WithEnvironment("SampleData__AiAgentAccounts", "true")
    .WithEnvironment("SampleData__Keycloak__Url", keycloakHttp)
    .WithEnvironment("Serilog__WriteTo__1__Args__serverUrl", seqIngestion);

// React frontends: Vite dev servers with hot reload, auto-installing dependencies on a fresh clone.
// Set EVENTLY_SKIP_WEB=true (or launch the `http-backend-only` profile) to skip Node orchestration.
bool skipWeb = string.Equals(Environment.GetEnvironmentVariable("EVENTLY_SKIP_WEB"), "true", StringComparison.OrdinalIgnoreCase);
if (!skipWeb && IsCommandAvailable("npm"))
{
    string webDir = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", "..", "Web"));
    string nodeModulesDir = Path.Combine(webDir, "node_modules");
    string lockFile = Path.Combine(webDir, "package-lock.json");
    string installedLockFile = Path.Combine(nodeModulesDir, ".package-lock.json");

    bool needsNpmInstall = !Directory.Exists(nodeModulesDir) ||
        (File.Exists(lockFile) && (!File.Exists(installedLockFile) ||
            File.GetLastWriteTimeUtc(lockFile) > File.GetLastWriteTimeUtc(installedLockFile)));

    IResourceBuilder<ExecutableResource>? webDeps = needsNpmInstall
        ? builder.AddExecutable("web-deps", "npm", webDir, "ci", "--no-audit", "--no-fund")
        : null;

    (string ResourceName, string AppName, int Port, string Script, string ClientId, string? AcrValues)[] webApps =
    [
        ("web", "storefront", 5173, "dev", "evently-public-client", null),
        ("web-studio", "studio", 5174, "dev:studio", "evently-studio", "2"),
        ("web-console", "console", 5175, "dev:console", "evently-console", "2")
    ];

    // Proxyless endpoints so Vite binds the fixed ports from vite.config.ts (5173/5174/5175) —
    // browsers and the Keycloak client's redirect URIs address each UI by URL.
    foreach ((string resourceName, string appName, int port, string script, string clientId, string? acrValues) in webApps)
    {
        // The Console has its own API and realm and gets no address of the marketplace hosts.
        bool isConsole = appName == "console";
        IResourceBuilder<ExecutableResource> frontend = builder
            .AddExecutable(resourceName, "npm", webDir, "run", script)
            .WithHttpEndpoint(port: port, name: "http")
            .WithEnvironment("VITE_APP", appName)
            .WithEnvironment("VITE_API_BASE_URL", (isConsole ? consoleApi : api).GetEndpoint("http"))
            .WithEnvironment("VITE_OIDC_AUTHORITY", isConsole ? KeycloakStaffRealm : KeycloakRealm)
            .WithEnvironment("VITE_OIDC_CLIENT_ID", clientId)
            .WithEnvironment("VITE_STOREFRONT_URL", "http://localhost:5173")
            .WithEnvironment("VITE_STUDIO_URL", "http://localhost:5174")
            .WithEnvironment("VITE_CONSOLE_URL", "http://localhost:5175");

        if (!isConsole)
        {
            frontend
                .WithEnvironment("VITE_TICKETING_BASE_URL", ticketingApi.GetEndpoint("http"))
                .WithEnvironment("VITE_PAYMENTS_BASE_URL", paymentsApi.GetEndpoint("http"));
        }

        if (acrValues is not null)
        {
            frontend.WithEnvironment("VITE_OIDC_ACR_VALUES", acrValues);
        }

        if (webDeps is not null)
        {
            frontend.WaitForCompletion(webDeps);
        }

        frontend.WithEndpointProxySupport(false);
    }
}

builder
    .AddDotnetProject("evently-gateway", "../../API/Evently.Gateway/Evently.Gateway.csproj")
    .WaitFor(api)
    .WaitFor(ticketingApi)
    .WaitFor(paymentsApi)
    .WithEnvironment("Authentication__MetadataAddress", ReferenceExpression.Create($"{keycloakHttp}/realms/evently/.well-known/openid-configuration"))
    .WithEnvironment("Authentication__TokenValidationParameters__ValidIssuers__0", ReferenceExpression.Create($"{keycloakHttp}/realms/evently"))
    .WithEnvironment("Authentication__TokenValidationParameters__ValidIssuers__1", "http://localhost:18080/realms/evently")
    .WithEnvironment("Authentication__AuthorizedParty", "evently-public-client")
    .WithEnvironment("Serilog__WriteTo__1__Args__serverUrl", seqIngestion)
    .WithEnvironment("ReverseProxy__Clusters__evently-cluster__Destinations__default__Address", api.GetEndpoint("http"))
    .WithEnvironment("ReverseProxy__Clusters__evently-ticketing-cluster__Destinations__default__Address", ticketingApi.GetEndpoint("http"))
    .WithEnvironment("ReverseProxy__Clusters__evently-payments-cluster__Destinations__default__Address", paymentsApi.GetEndpoint("http"));

// Note: the React frontends are orchestrated above via `npm run dev*`,
// keeping their ports fixed at 5173/5174/5175 for browser + Keycloak redirects.

await builder.Build().RunAsync();

static bool IsCommandAvailable(string command)
{
    string? pathEnv = Environment.GetEnvironmentVariable("PATH");
    if (string.IsNullOrWhiteSpace(pathEnv))
    {
        return false;
    }

    string extSource = OperatingSystem.IsWindows()
        ? Environment.GetEnvironmentVariable("PATHEXT") ?? ".exe;.cmd;.bat"
        : string.Empty;

    string[] pathExt = string.IsNullOrEmpty(extSource)
        ? [string.Empty]
        : extSource.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    foreach (string directory in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
        foreach (string ext in pathExt)
        {
            string candidate = Path.Combine(directory, command + ext);
            if (File.Exists(candidate))
            {
                return true;
            }
        }
    }

    return false;
}
