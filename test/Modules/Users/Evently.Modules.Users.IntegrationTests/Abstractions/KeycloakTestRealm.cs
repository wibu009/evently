using System.Net.Http.Json;
using System.Text.Json;

namespace Evently.Modules.Users.IntegrationTests.Abstractions;

/// <summary>
/// Adjusts the imported test realm for headless testing. Production keeps direct
/// access grants disabled (OAuth 2.1), but the integration tests obtain tokens
/// through the password grant because there is no browser to run the
/// authorization-code flow — so the fixture re-enables it on the test Keycloak only.
/// </summary>
internal static class KeycloakTestRealm
{
    /// <summary>A client for the admin API of the throwaway test Keycloak.</summary>
    public static async Task<HttpClient> SignInAsAdminAsync(string realmBaseUrl, CancellationToken cancellationToken = default)
    {
        HttpClient client = new();

        using FormUrlEncodedContent tokenRequest = new(
        [
            new KeyValuePair<string, string>("client_id", "admin-cli"),
            new KeyValuePair<string, string>("grant_type", "password"),
            new KeyValuePair<string, string>("username", "admin"),
            new KeyValuePair<string, string>("password", "admin")
        ]);

        HttpResponseMessage tokenResponse = await client.PostAsync($"{realmBaseUrl}realms/master/protocol/openid-connect/token", tokenRequest, cancellationToken);
        tokenResponse.EnsureSuccessStatusCode();
        Dictionary<string, JsonElement>? token = await tokenResponse.Content.ReadFromJsonAsync<Dictionary<string, JsonElement>>(cancellationToken);
        client.DefaultRequestHeaders.Authorization = new("Bearer", token!["access_token"].GetString()!);

        return client;
    }

    public static async Task AllowDirectGrantsAsync(string realmBaseUrl, CancellationToken cancellationToken = default)
    {
        using HttpClient client = new();

        using FormUrlEncodedContent tokenRequest = new(
        [
            new KeyValuePair<string, string>("client_id", "admin-cli"),
            new KeyValuePair<string, string>("grant_type", "password"),
            new KeyValuePair<string, string>("username", "admin"),
            new KeyValuePair<string, string>("password", "admin")
        ]);

        HttpResponseMessage tokenResponse = await client.PostAsync(
            $"{realmBaseUrl}realms/master/protocol/openid-connect/token",
            tokenRequest,
            cancellationToken);
        tokenResponse.EnsureSuccessStatusCode();

        Dictionary<string, JsonElement>? token =
            await tokenResponse.Content.ReadFromJsonAsync<Dictionary<string, JsonElement>>(cancellationToken);
        string adminToken = token!["access_token"].GetString()!;

        client.DefaultRequestHeaders.Authorization = new("Bearer", adminToken);

        HttpResponseMessage clientsResponse = await client.GetAsync(
            $"{realmBaseUrl}admin/realms/evently/clients?clientId=evently-public-client",
            cancellationToken);
        clientsResponse.EnsureSuccessStatusCode();

        List<Dictionary<string, JsonElement>>? representations =
            await clientsResponse.Content.ReadFromJsonAsync<List<Dictionary<string, JsonElement>>>(cancellationToken);
        string clientId = representations![0]["id"].GetString()!;

        HttpResponseMessage clientResponse = await client.GetAsync(
            $"{realmBaseUrl}admin/realms/evently/clients/{clientId}",
            cancellationToken);
        clientResponse.EnsureSuccessStatusCode();

        Dictionary<string, object?>? representation =
            await clientResponse.Content.ReadFromJsonAsync<Dictionary<string, object?>>(cancellationToken);
        representation!["directAccessGrantsEnabled"] = true;

        HttpResponseMessage updateResponse = await client.PutAsJsonAsync(
            $"{realmBaseUrl}admin/realms/evently/clients/{clientId}",
            representation,
            cancellationToken);
        updateResponse.EnsureSuccessStatusCode();
    }

    /// <summary>
    /// Stands in for the user clicking the link of Keycloak's verification email (public sign-ups start
    /// unverified and cannot sign in until they do).
    /// </summary>
    public static async Task MarkEmailVerifiedAsync(string realmBaseUrl, string email, CancellationToken cancellationToken = default)
    {
        using HttpClient client = new();

        using FormUrlEncodedContent tokenRequest = new(
        [
            new KeyValuePair<string, string>("client_id", "admin-cli"),
            new KeyValuePair<string, string>("grant_type", "password"),
            new KeyValuePair<string, string>("username", "admin"),
            new KeyValuePair<string, string>("password", "admin")
        ]);

        HttpResponseMessage tokenResponse = await client.PostAsync($"{realmBaseUrl}realms/master/protocol/openid-connect/token", tokenRequest, cancellationToken);
        tokenResponse.EnsureSuccessStatusCode();
        Dictionary<string, JsonElement>? token = await tokenResponse.Content.ReadFromJsonAsync<Dictionary<string, JsonElement>>(cancellationToken);
        client.DefaultRequestHeaders.Authorization = new("Bearer", token!["access_token"].GetString()!);

        List<Dictionary<string, JsonElement>>? users = await client.GetFromJsonAsync<List<Dictionary<string, JsonElement>>>(
            $"{realmBaseUrl}admin/realms/evently/users?email={Uri.EscapeDataString(email)}&exact=true",
            cancellationToken);
        if (users is not { Count: > 0 })
        {
            return;
        }

        string id = users[0]["id"].GetString()!;
        HttpResponseMessage update = await client.PutAsJsonAsync(
            $"{realmBaseUrl}admin/realms/evently/users/{id}",
            new Dictionary<string, object> { ["emailVerified"] = true, ["requiredActions"] = Array.Empty<string>() },
            cancellationToken);
        update.EnsureSuccessStatusCode();
    }

    /// <summary>The credential types Keycloak holds for the user (for example <c>password</c>, <c>otp</c>).</summary>
    public static async Task<IReadOnlyList<string>> GetCredentialTypesAsync(string realmBaseUrl, string email, CancellationToken cancellationToken = default)
    {
        using HttpClient client = new();

        using FormUrlEncodedContent tokenRequest = new(
        [
            new KeyValuePair<string, string>("client_id", "admin-cli"),
            new KeyValuePair<string, string>("grant_type", "password"),
            new KeyValuePair<string, string>("username", "admin"),
            new KeyValuePair<string, string>("password", "admin")
        ]);

        HttpResponseMessage tokenResponse = await client.PostAsync($"{realmBaseUrl}realms/master/protocol/openid-connect/token", tokenRequest, cancellationToken);
        tokenResponse.EnsureSuccessStatusCode();
        Dictionary<string, JsonElement>? token = await tokenResponse.Content.ReadFromJsonAsync<Dictionary<string, JsonElement>>(cancellationToken);
        client.DefaultRequestHeaders.Authorization = new("Bearer", token!["access_token"].GetString()!);

        List<Dictionary<string, JsonElement>>? users = await client.GetFromJsonAsync<List<Dictionary<string, JsonElement>>>(
            $"{realmBaseUrl}admin/realms/evently/users?email={Uri.EscapeDataString(email)}&exact=true",
            cancellationToken);
        string userId = users![0]["id"].GetString()!;

        List<Dictionary<string, JsonElement>>? credentials = await client.GetFromJsonAsync<List<Dictionary<string, JsonElement>>>(
            $"{realmBaseUrl}admin/realms/evently/users/{userId}/credentials",
            cancellationToken);

        return [.. credentials!.Select(c => c["type"].GetString()!)];
    }
}
