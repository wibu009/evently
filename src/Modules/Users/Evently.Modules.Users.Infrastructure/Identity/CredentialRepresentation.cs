using System.Text.Json.Serialization;

namespace Evently.Modules.Users.Infrastructure.Identity;

/// <summary>
/// A Keycloak credential. Passwords carry <see cref="Value"/>; an authenticator (<c>otp</c>) carries the secret and its
/// parameters as the JSON strings Keycloak stores.
/// </summary>
internal sealed record CredentialRepresentation(
    string Type,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Value = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? Temporary = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? SecretData = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? CredentialData = null);
