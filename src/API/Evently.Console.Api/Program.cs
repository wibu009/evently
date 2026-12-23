using System.Reflection;
using Evently.Common.Infrastructure.Data;
using Evently.Common.Application.Authorization;
using Evently.Common.Infrastructure;
using Evently.Common.Infrastructure.Configuration;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Security;
using Evently.Console.Api.Data;
using Evently.Console.Api.Extensions;
using Evently.Console.Api.Middleware;
using Evently.Console.Api.OpenTelemetry;
using Evently.Console.Api.Security;
using Evently.Console.Api.Seeding;
using Evently.Modules.Events.Infrastructure;
using Evently.Modules.Organizations.Infrastructure;
using Evently.Modules.Ticketing.Infrastructure;
using Evently.Modules.Users.Infrastructure;
using Evently.ServiceDefaults;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;
using Serilog;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddTrustedForwardedHeaders();
builder.AddAbuseProtection();

builder.Host.UseSerilog((context, loggerConfig) => loggerConfig.ReadFrom.Configuration(context.Configuration));

// Module setup: the staff side of each module only (HostSurface.Console), see docs/console-isolation.md.
builder.Services.AddUsersModule(builder.Configuration, HostSurface.Console);
builder.Services.AddOrganizationsModule(builder.Configuration, HostSurface.Console);
builder.Services.AddEventsModule(builder.Configuration, HostSurface.Console);
builder.Services.AddTicketingModule(builder.Configuration, HostSurface.Console);

builder.Services.AddInfrastructure(DiagnosticsConfig.ServiceName, builder.Configuration, HostSurface.Console);
builder.Services.AddTransient<IClaimsTransformation, StaffClaimsTransformation>();

// Staff protections
builder.Services
    .AddOptions<ConsoleOptions>()
    .Bind(builder.Configuration.GetSection(ConsoleOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<ConsoleOptions>, ConsoleOptionsValidator>();
builder.Services.AddScoped<StaffSecurityStore>();
builder.Services.AddScoped<SecurityAlerts>();
builder.Services.AddEndpointsFromAssembly(Assembly.GetExecutingAssembly(), HostSurface.Console);

builder.Services.AddDbContext<ConsoleDbContext>(options => options
    .UseNpgsql(
        builder.Configuration.GetConnectionStringOrThrow("writedb"),
        npgsql => npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, ConsoleDbContext.Schema))
    .UseSnakeCaseNamingConvention());

// Demo staff are a development convenience only: never registered outside Development (and each account is opt-in).
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddHttpClient<StaffAccountsSeeder>();
    builder.Services.AddHostedService<StaffAccountsSeederService>();
}

// Two people changing the same thing at once: the later one is told to look again (409), not shown an error page.
builder.Services.AddExceptionHandler<ConcurrencyExceptionHandler>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddCors();
builder.Services.AddOpenApiDocumentation();

builder.Services
    .AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionStringOrThrow("writedb"))
    .AddUrlGroup(new Uri(builder.Configuration.GetValueOrThrow<string>("KeyCloak:HealthUrl")), HttpMethod.Get, "keycloak");

WebApplication app = builder.Build();

// First: the allowlist, the security log and the rate limits all need the real client address.
app.UseForwardedHeaders();

app.UseApiSecurityHeaders();

app.UseMiddleware<NetworkAllowlistMiddleware>();

// One browser origin, in Development too: nothing but the Console web app has a reason to call this host.
string[] allowedOrigins = [.. app.Services.GetRequiredService<IOptions<ConsoleOptions>>().Value.AllowedOrigins];
app.UseCors(cors => cors
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .WithExposedHeaders(BrowserHeaders.Exposed));

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();

    app.ApplyMigrations();
}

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

// Between authentication and authorization: a locked account gets nothing, whatever its token says.
app.UseMiddleware<StaffSessionMiddleware>();

app.UseAuthorization();

app.UseAbuseProtectionPolicies();

// Last gate before a handler that returns personal data in full.
app.UseMiddleware<PersonalDataAccessMiddleware>();

await app.RunAsync();

#pragma warning disable CA1515
public partial class Program;
#pragma warning restore CA1515
