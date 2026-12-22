using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using Evently.Common.Application.Email;
using Evently.Modules.Events.Infrastructure.Database;
using Evently.Modules.Organizations.Infrastructure.Database;
using Evently.Modules.Ticketing.Infrastructure.Database;
using Evently.Modules.Users.Infrastructure.Database;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Testcontainers.PostgreSql;

namespace Evently.Console.Api.IntegrationTests.Abstractions;

/// <summary>
/// The real Console host on a real database. Only the identity provider is replaced, by a key pair: tokens go through the
/// host's own validation, so a wrong issuer, audience, client or role fails here exactly as it would in production.
/// </summary>
#pragma warning disable CA1515
public sealed class ConsoleApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
#pragma warning restore CA1515
{
    public const string StaffIssuer = "https://idp.test/realms/evently-staff";
    public const string MarketplaceIssuer = "https://idp.test/realms/evently";
    public const string Audience = "evently-console-api";
    public const int RevealsPerDay = 4;
    public const int ExportsPerDay = 3;
    public const int DeniedAttemptsBeforeLock = 2;
    public const string ClientAddressHeader = "X-Test-Client-Address";

    private static readonly RsaSecurityKey SigningKey = new(RSA.Create(2048)) { KeyId = "staff" };

    static ConsoleApiFactory()
    {
        // See the other factories: disposing the fixture removes the container.
        Environment.SetEnvironmentVariable("TESTCONTAINERS_RYUK_DISABLED", "true");
    }

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17.5")
        .WithDatabase("evently")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    internal RecordingEmailSender Emails { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // UseSetting reaches the configuration that Program reads while it registers services.
        builder.UseSetting("ConnectionStrings:writedb", _postgres.GetConnectionString());
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:writedb"] = _postgres.GetConnectionString(),
            ["SampleData:Enabled"] = "false",
            ["Authentication:Audience"] = Audience,
            ["Authentication:TokenValidationParameters:ValidIssuers:0"] = StaffIssuer,
            ["Authentication:TokenValidationParameters:ValidIssuers:1"] = StaffIssuer,
            // Switches that relax the public hosts in tests. This host must ignore them.
            ["Authentication:StepUp:Enforced"] = "false",
            ["Authentication:EnforceClientApps"] = "false",
            ["Console:DataProtection:DailyReveals"] = $"{RevealsPerDay}",
            ["Console:DataProtection:DailyExports"] = $"{ExportsPerDay}",
            ["Console:DataProtection:DeniedAttemptsBeforeLock"] = $"{DeniedAttemptsBeforeLock}"
        }));

        builder.ConfigureTestServices(services =>
        {
            services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                var idp = new OpenIdConnectConfiguration { Issuer = StaffIssuer };
                idp.SigningKeys.Add(SigningKey);
                options.Configuration = idp;
            });
            services.AddSingleton<IStartupFilter, ClientAddressFilter>();
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
        });
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        using IServiceScope scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<UsersDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<OrganizationsDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<EventsDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<TicketingDbContext>().Database.MigrateAsync();
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    internal static string Token(TokenSpec spec)
    {
        DateTime now = DateTime.UtcNow;
        Dictionary<string, object> claims = new()
        {
            ["sub"] = spec.StaffId.ToString(),
            ["azp"] = spec.Client,
            ["acr"] = spec.Acr,
            ["auth_time"] = DateTimeOffset.UtcNow.Subtract(spec.SignInAge).ToUnixTimeSeconds(),
            ["email"] = $"{spec.StaffId:N}@staff.test",
            ["name"] = $"Staff {spec.StaffId:N}",
            ["realm_access"] = new Dictionary<string, object> { ["roles"] = spec.Roles }
        };

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = spec.Issuer,
            Audience = spec.Audience,
            Claims = claims,
            NotBefore = now.AddMinutes(-1),
            Expires = now.AddMinutes(5),
            SigningCredentials = new SigningCredentials(spec.Key ?? SigningKey, SecurityAlgorithms.RsaSha256)
        });
    }

    private sealed class ClientAddressFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, following) =>
            {
                string address = context.Request.Headers[ClientAddressHeader].FirstOrDefault() ?? "127.0.0.1";
                context.Connection.RemoteIpAddress = IPAddress.Parse(address);

                return following(context);
            });
            next(app);
        };
    }
}

internal sealed record TokenSpec(Guid StaffId)
{
    public string Issuer { get; init; } = ConsoleApiFactory.StaffIssuer;
    public string Audience { get; init; } = ConsoleApiFactory.Audience;
    public string Client { get; init; } = "evently-console";
    public string Acr { get; init; } = "2";
    public TimeSpan SignInAge { get; init; } = TimeSpan.FromMinutes(1);
    public string[] Roles { get; init; } = ["administrator"];
    public SecurityKey? Key { get; init; }
}

internal sealed class RecordingEmailSender : IEmailSender
{
    public ConcurrentQueue<EmailMessage> Sent { get; } = new();

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        Sent.Enqueue(message);

        return Task.CompletedTask;
    }
}
