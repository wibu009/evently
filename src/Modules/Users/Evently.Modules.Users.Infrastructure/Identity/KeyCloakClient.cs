using System.Net.Http.Json;

namespace Evently.Modules.Users.Infrastructure.Identity;

internal sealed class KeyCloakClient(HttpClient httpClient)
{
    private static readonly string[] NewPasswordActions = ["UPDATE_PASSWORD"];

    internal async Task<string> RegisterUserAsync(UserRepresentation user,
        CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response = await httpClient.PostAsJsonAsync("users", user, cancellationToken);

        response.EnsureSuccessStatusCode();

        return ExtractIdentityIdFromLocationHeader(response);
    }

    internal async Task<List<UserSummaryRepresentation>> ListUsersAsync(int page, int pageSize,
        CancellationToken cancellationToken = default)
    {
        string resource = $"users?briefRepresentation=true&first={page * pageSize}&max={pageSize}";
        HttpResponseMessage response = await httpClient.GetAsync(resource, cancellationToken);

        response.EnsureSuccessStatusCode();

        List<UserSummaryRepresentation>? users = await response.Content.ReadFromJsonAsync<List<UserSummaryRepresentation>>(cancellationToken);

        return users ?? [];
    }

    // Uses only what the service account's manage-users role allows (no realm read access):
    // GET users/{id}/role-mappings/realm/available, then POST users/{id}/role-mappings/realm.
    internal async Task AssignRealmRoleAsync(string identityId, string roleName, CancellationToken cancellationToken = default)
    {
        string mappings = $"users/{Uri.EscapeDataString(identityId)}/role-mappings/realm";

        List<RoleRepresentation> assigned =
            await httpClient.GetFromJsonAsync<List<RoleRepresentation>>(mappings, cancellationToken) ?? [];
        if (assigned.Exists(r => r.Name == roleName))
        {
            return;
        }

        List<RoleRepresentation> available =
            await httpClient.GetFromJsonAsync<List<RoleRepresentation>>($"{mappings}/available", cancellationToken) ?? [];
        RoleRepresentation role = available.Find(r => r.Name == roleName)
            ?? throw new InvalidOperationException($"The realm role '{roleName}' does not exist or cannot be assigned.");

        HttpResponseMessage response = await httpClient.PostAsJsonAsync(mappings, new[] { role }, cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    internal async Task DeletePasswordsAsync(string identityId, CancellationToken cancellationToken = default)
    {
        string credentials = $"users/{Uri.EscapeDataString(identityId)}/credentials";

        List<StoredCredential> stored = await httpClient.GetFromJsonAsync<List<StoredCredential>>(credentials, cancellationToken) ?? [];
        foreach (StoredCredential password in stored.Where(c => c.Type == "password"))
        {
            HttpResponseMessage response = await httpClient.DeleteAsync($"{credentials}/{Uri.EscapeDataString(password.Id)}", cancellationToken);
            response.EnsureSuccessStatusCode();
        }
    }

    internal async Task EndSessionsAsync(string identityId, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response = await httpClient.PostAsync($"users/{Uri.EscapeDataString(identityId)}/logout", content: null, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    internal async Task SendNewPasswordEmailAsync(string identityId, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response = await httpClient.PutAsJsonAsync(
            $"users/{Uri.EscapeDataString(identityId)}/execute-actions-email",
            NewPasswordActions,
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private sealed record StoredCredential(string Id, string Type);

    private static string ExtractIdentityIdFromLocationHeader(HttpResponseMessage httpResponseMessage)
    {
        const string usersSegmentName = "users/";

        string? locationHeader = httpResponseMessage.Headers.Location?.PathAndQuery;
        if (locationHeader is null)
        {
            throw new InvalidOperationException("Location header is null");
        }

        int userSegmentValueIndex =
            locationHeader.IndexOf(usersSegmentName, StringComparison.InvariantCultureIgnoreCase);

        string identityId = locationHeader[(userSegmentValueIndex + usersSegmentName.Length)..];

        return identityId;
    }
}