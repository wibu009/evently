using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Evently.Api.Seeding;
using Evently.Console.Api.Security;

namespace Evently.Console.Api.Seeding;

internal sealed class StaffAccountsSeederService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<StaffAccountsSeederService> logger) : BackgroundService
{
    private const int MaxAttempts = 12;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        List<DemoStaff> staff = [];
        if (SampleDataFlags.StaffAccounts(configuration, environment))
        {
            staff.Add(new DemoStaff(DemoCredentials.StaffEmail, "Ada", "Admin", OtpSecret: null));
        }

        if (SampleDataFlags.AiAgentAccounts(configuration, environment))
        {
            staff.Add(new DemoStaff(DemoCredentials.AiAdminEmail, "AI", "Admin", DemoCredentials.AiOtpSecret));
        }

        for (int attempt = 1; staff.Count > 0 && attempt <= MaxAttempts; attempt++)
        {
            try
            {
                await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<StaffAccountsSeeder>().SeedAsync(staff, stoppingToken);
                return;
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException && !stoppingToken.IsCancellationRequested)
            {
                logger.LogInformation(exception, "Identity provider not ready for the demo staff yet ({Attempt}/{Max})", attempt, MaxAttempts);
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }
    }
}

internal sealed record DemoStaff(string Email, string FirstName, string LastName, string? OtpSecret);

/// <summary>
/// Creates missing demo staff in the staff realm with Keycloak's development bootstrap administrator. In a real environment
/// staff accounts are created by hand in Keycloak; this host has no credential for it and offers no endpoint. Existing
/// accounts are left exactly as they are (password, authenticator, roles).
/// </summary>
internal sealed class StaffAccountsSeeder(HttpClient http, IConfiguration configuration, ILogger<StaffAccountsSeeder> logger)
{
    private const string TotpCredentialData = "{\"subType\":\"totp\",\"digits\":6,\"counter\":0,\"period\":30,\"algorithm\":\"HmacSHA1\"}";

    public async Task SeedAsync(IReadOnlyList<DemoStaff> staff, CancellationToken cancellationToken)
    {
        string? keycloak = configuration["SampleData:Keycloak:Url"]?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(keycloak))
        {
            logger.LogWarning("Demo staff skipped: SampleData:Keycloak:Url is not set");
            return;
        }

        string realm = $"{keycloak}/admin/realms/{configuration["SampleData:Keycloak:Realm"] ?? "evently-staff"}";
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await SignInAsync(keycloak, cancellationToken));

        RoleRepresentation role = await http.GetFromJsonAsync<RoleRepresentation>(new Uri($"{realm}/roles/{StaffClaimsTransformation.StaffRole}"), cancellationToken)
                                  ?? throw new HttpRequestException("The staff role is missing in the staff realm");

        for (int i = 0; i < staff.Count; i++)
        {
            await CreateAsync(realm, role, staff[i], $"{i + 1} of {staff.Count}", cancellationToken);
        }
    }

    private async Task CreateAsync(string realm, RoleRepresentation role, DemoStaff member, string label, CancellationToken cancellationToken)
    {
        List<object> credentials = [new { type = "password", value = DemoCredentials.DemoPassword, temporary = false }];
        if (member.OtpSecret is not null)
        {
            credentials.Add(new { type = "otp", secretData = JsonSerializer.Serialize(new { value = member.OtpSecret }), credentialData = TotpCredentialData });
        }

        using HttpResponseMessage created = await http.PostAsJsonAsync(new Uri($"{realm}/users"), new
        {
            username = member.Email,
            email = member.Email,
            firstName = member.FirstName,
            lastName = member.LastName,
            enabled = true,
            emailVerified = true,
            credentials
        }, cancellationToken);

        if (created.StatusCode == HttpStatusCode.Conflict)
        {
            logger.LogInformation("Demo staff {Label} already exists", label);
            return;
        }

        created.EnsureSuccessStatusCode();

        using HttpResponseMessage granted = await http.PostAsJsonAsync(
            new Uri($"{created.Headers.Location}/role-mappings/realm"), new[] { role }, cancellationToken);
        if (granted.IsSuccessStatusCode)
        {
            logger.LogInformation("Seeded demo staff {Label}", label);
            return;
        }

        logger.LogWarning("Demo staff {Label} was created without the staff role ({Status})", label, granted.StatusCode);
    }

    private async Task<string> SignInAsync(string keycloak, CancellationToken cancellationToken)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = "admin-cli",
            ["username"] = configuration["SampleData:Keycloak:AdminUser"] ?? string.Empty,
            ["password"] = configuration["SampleData:Keycloak:AdminPassword"] ?? string.Empty
        });
        using HttpResponseMessage response = await http.PostAsync(new Uri($"{keycloak}/realms/master/protocol/openid-connect/token"), form, cancellationToken);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken))?.AccessToken
               ?? throw new HttpRequestException("Keycloak returned no token");
    }

    private sealed record TokenResponse([property: JsonPropertyName("access_token")] string AccessToken);

    private sealed record RoleRepresentation([property: JsonPropertyName("id")] string Id, [property: JsonPropertyName("name")] string Name);
}
