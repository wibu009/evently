namespace Evently.Modules.Users.Infrastructure.Identity;

internal sealed class KeyCloakOptions
{
    /// <summary>The service-account secret of the realm export that ships in the repository. Development only: refused elsewhere.</summary>
    public const string DevelopmentConfidentialClientSecret = "PzotcrvZRF9BHCKcUxdKfHWlIPECG49k";

    public const int MinConfidentialClientSecretLength = 32;

    public string AdminUrl { get; init; }
    public string TokenUrl { get; init; }
    public string ConfidentialClientId { get; init; }
    public string ConfidentialClientSecret { get; init; }
    public string PublicClientId { get; init; }
}