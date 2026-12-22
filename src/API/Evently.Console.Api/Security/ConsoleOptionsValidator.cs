using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Options;

namespace Evently.Console.Api.Security;

/// <summary>
/// Fails startup on an unsafe staff host. The token settings are checked here as well, because on this host a wrong audience
/// or issuer would let marketplace tokens in.
/// </summary>
internal sealed class ConsoleOptionsValidator(IHostEnvironment environment, IConfiguration configuration) : IValidateOptions<ConsoleOptions>
{
    // Keycloak's default audience, present in the tokens of every realm: useless as a boundary.
    private const string SharedAudience = "account";

    public ValidateOptionsResult Validate(string? name, ConsoleOptions options)
    {
        List<string> failures = [];

        CheckNetworks(failures, options);
        CheckDataProtection(failures, options.DataProtection);
        CheckAuthentication(failures);

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private void CheckNetworks(List<string> failures, ConsoleOptions options)
    {
        if (options.AllowedNetworks.Count == 0)
        {
            failures.Add("Console:AllowedNetworks must list the networks staff connect from (CIDR).");
        }

        foreach (string cidr in options.AllowedNetworks)
        {
            if (!IPNetwork.TryParse(cidr, out IPNetwork network))
            {
                failures.Add($"Console:AllowedNetworks contains '{cidr}', which is not a CIDR range.");
            }
            else if (network.PrefixLength < (network.BaseAddress.AddressFamily == AddressFamily.InterNetworkV6 ? 16 : 8))
            {
                failures.Add($"Console:AllowedNetworks contains '{cidr}', which is too broad for a staff host.");
            }
        }

        bool isDevelopment = environment.IsDevelopment();
        if (options.AllowedOrigins.Count == 0 || options.AllowedOrigins.Any(o =>
                !Uri.TryCreate(o, UriKind.Absolute, out Uri? origin) || (origin.Scheme != Uri.UriSchemeHttps && !isDevelopment)))
        {
            failures.Add("Console:AllowedOrigins must list the Console web origin (https outside Development).");
        }
    }

    private void CheckDataProtection(List<string> failures, DataProtectionOptions options)
    {
        if (options.DailyReveals is < 1 or > 1000 || options.DailyExports is < 1 or > 100 ||
            options.DeniedAttemptsBeforeLock is < 1 or > 100 || options.ApprovalLifetimeMinutes is < 5 or > 1440)
        {
            failures.Add("Console:DataProtection values are out of range.");
        }

        if (!environment.IsDevelopment() && !options.AlertEmail.Contains('@', StringComparison.Ordinal))
        {
            failures.Add("Console:DataProtection:AlertEmail is required outside Development, so an abused account is noticed.");
        }

        if (!environment.IsDevelopment() && string.IsNullOrWhiteSpace(configuration["Email:Smtp:Host"]))
        {
            failures.Add("Email:Smtp:Host is required outside Development: security alerts are sent by email.");
        }
    }

    private void CheckAuthentication(List<string> failures)
    {
        string? audience = configuration["Authentication:Audience"];
        if (string.IsNullOrWhiteSpace(audience) || string.Equals(audience, SharedAudience, StringComparison.OrdinalIgnoreCase))
        {
            failures.Add("Authentication:Audience must be the Console API's own audience.");
        }

        string[] issuers = configuration.GetSection("Authentication:TokenValidationParameters:ValidIssuers").Get<string[]>() ?? [];
        if (issuers.Length == 0 || Array.Exists(issuers, string.IsNullOrWhiteSpace))
        {
            failures.Add("Authentication:TokenValidationParameters:ValidIssuers must name the staff realm.");
        }

        if (environment.IsDevelopment())
        {
            return;
        }

        if (!configuration.GetValue("Authentication:RequireHttpsMetadata", defaultValue: true) ||
            !IsHttps(configuration["Authentication:MetadataAddress"]) ||
            !Array.TrueForAll(issuers, IsHttps))
        {
            failures.Add("Authentication: the staff realm's metadata address and issuers must use https outside Development.");
        }
    }

    private static bool IsHttps(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) && uri.Scheme == Uri.UriSchemeHttps;
}
