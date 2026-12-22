using Evently.Common.Security;
using Evently.Common.Infrastructure;
using Evently.Common.Infrastructure.Configuration;
using Evently.Common.Presentation.Endpoints;
using Evently.Modules.Ticketing.Infrastructure;
using Evently.ServiceDefaults;
using Evently.Ticketing.Api.Extensions;
using Evently.Ticketing.Api.Middleware;
using Evently.Ticketing.Api.OpenTelemetry;
using Evently.Ticketing.Api.Seeding;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using MongoDB.Driver;
using RabbitMQ.Client;
using Scalar.AspNetCore;
using Serilog;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddTrustedForwardedHeaders();
builder.AddAbuseProtection();

//Logging Setup
builder.Host.UseSerilog((context, loggerConfig) => loggerConfig.ReadFrom.Configuration(context.Configuration));

// Module Setup
builder.Configuration.AddModuleConfiguration("ticketing");

builder.Services.AddTicketingModule(builder.Configuration);

builder.Services.AddInfrastructure(DiagnosticsConfig.ServiceName, builder.Configuration);

// Sample orders are a development convenience only: never registered outside Development
// (the seeder also requires SampleData:Enabled and the fake payment gateway).
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddHostedService<SampleOrdersSeeder>();
}

// Other Setup
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddCors();

builder.Services.AddOpenApiDocumentation();

builder.Services
    .AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionStringOrThrow("writedb"))
    .AddMongoDb(_ => new MongoClient(builder.Configuration.GetConnectionStringOrThrow("readdatabase")))
    .AddRedis(builder.Configuration.GetConnectionStringOrThrow("cache"))
    .AddRabbitMQ(_ => new ConnectionFactory
        {
            Uri = new Uri(builder.Configuration.GetConnectionStringOrThrow("queue"))
        }
        .CreateConnectionAsync().GetAwaiter().GetResult())
    .AddUrlGroup(new Uri(builder.Configuration.GetValueOrThrow<string>("KeyCloak:HealthUrl")), HttpMethod.Get, "keycloak");

WebApplication app = builder.Build();

// First: every later step (audit, evidence, rate limits) sees the real client address.
app.UseForwardedHeaders();

app.UseApiSecurityHeaders();

// Production: only the three front ends (Storefront, Studio, Console) may call the API from a browser.
string[] allowedOrigins = app.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (!app.Environment.IsDevelopment() && allowedOrigins.Length > 0)
{
    app.UseCors(cors => cors.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().WithExposedHeaders(BrowserHeaders.Exposed));
}

if (app.Environment.IsDevelopment())
{
    app.UseCors(corsPolicyBuilder =>
        corsPolicyBuilder.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod().WithExposedHeaders(BrowserHeaders.Exposed));

    app.MapOpenApi();
    app.MapScalarApiReference();
    
    app.ApplyMigrations();
}

// Before logging and authentication: a flood is refused before it costs anything (after CORS, so the 429 stays readable).
app.UseAbuseGuard();

app.MapEndpoints();

app.MapDefaultEndpoints();

app.MapHealthChecks("health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.UseLogContextTraceLogging();
app.UseSerilogRequestLogging();

app.UseExceptionHandler();

app.UseAuthentication();
app.UseAuthorization();

// After authentication: per-user limits, the named endpoint policies and request timeouts.
app.UseAbuseProtectionPolicies();

await app.RunAsync();

#pragma warning disable CA1515
public partial class Program;
#pragma warning restore CA1515
