using Evently.Common.Security;
using Evently.Gateway.Authentication;
using Evently.Gateway.Middleware;
using Evently.Gateway.OpenTelemetry;
using Evently.ServiceDefaults;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddTrustedForwardedHeaders();
builder.AddAbuseProtection();

// Logging Setup
builder.Host.UseSerilog((context, loggerConfig) => loggerConfig.ReadFrom.Configuration(context.Configuration));

// Reverse Proxy Setup
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// OpenTelemetry Setup
builder.Services
    .AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService(DiagnosticsConfig.ServiceName))
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddSource("Yarp.ReverseProxy");

        tracing.AddOtlpExporter();
    });

// Authentication Setup
builder.Services.AddAuthorization();
builder.Services.AddAuthentication().AddJwtBearer();
builder.Services.ConfigureOptions<JwtBearerConfigureOptions>();

WebApplication app = builder.Build();

app.UseForwardedHeaders();

app.UseApiSecurityHeaders();

// The public entry point: floods and abusive clients are refused here, before logging, authentication and the proxy.
app.UseAbuseGuard();

app.UseLogContextTraceLogging();
app.UseSerilogRequestLogging();

app.UseAuthentication();
app.UseAuthorization();

// Per-user limits and the named policies that routes reference (RateLimiterPolicy).
app.UseAbuseProtectionPolicies();

app.MapReverseProxy();

app.MapDefaultEndpoints();

await app.RunAsync();
