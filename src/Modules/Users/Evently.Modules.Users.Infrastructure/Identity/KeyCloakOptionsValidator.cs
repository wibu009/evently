using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Users.Infrastructure.Identity;

/// <summary>
/// Fails startup on an unsafe identity-provider setup. The service-account secret can create, change and delete every user,
/// so outside Development it must be a real secret (never the one in the repository's realm export) and it may only travel
/// over TLS.
/// </summary>
internal sealed class KeyCloakOptionsValidator(IHostEnvironment environment) : IValidateOptions<KeyCloakOptions>
{
    public ValidateOptionsResult Validate(string? name, KeyCloakOptions options)
    {
        List<string> failures = [];
        bool isDevelopment = environment.IsDevelopment();

        CheckUrl(failures, "Users:KeyCloak:AdminUrl", options.AdminUrl, isDevelopment);
        CheckUrl(failures, "Users:KeyCloak:TokenUrl", options.TokenUrl, isDevelopment);

        if (string.IsNullOrWhiteSpace(options.ConfidentialClientId))
        {
            failures.Add("Users:KeyCloak:ConfidentialClientId is required.");
        }

        if (string.IsNullOrWhiteSpace(options.PublicClientId))
        {
            failures.Add("Users:KeyCloak:PublicClientId is required.");
        }

        if (string.IsNullOrWhiteSpace(options.ConfidentialClientSecret))
        {
            failures.Add("Users:KeyCloak:ConfidentialClientSecret is required.");
        }
        else if (!isDevelopment &&
                 (options.ConfidentialClientSecret == KeyCloakOptions.DevelopmentConfidentialClientSecret ||
                  options.ConfidentialClientSecret.Length < KeyCloakOptions.MinConfidentialClientSecretLength))
        {
            failures.Add($"Users:KeyCloak:ConfidentialClientSecret must be a secret of at least {KeyCloakOptions.MinConfidentialClientSecretLength} characters outside Development (the development secret from the repository's realm export is refused). Rotate it in Keycloak and pass the new value through the environment.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static void CheckUrl(List<string> failures, string setting, string? value, bool isDevelopment)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            failures.Add($"{setting} must be an absolute http(s) URL.");
            return;
        }

        if (!isDevelopment && uri.Scheme != Uri.UriSchemeHttps)
        {
            failures.Add($"{setting} must use https outside Development (the client secret travels in these requests).");
        }
    }
}
