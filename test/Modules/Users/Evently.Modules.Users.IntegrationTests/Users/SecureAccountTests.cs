using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Evently.Common.Domain;
using Evently.Modules.Users.Application.Users.RegisterUser;
using Evently.Modules.Users.Application.Users.SecureAccount;
using Evently.Modules.Users.Domain.Users;
using Evently.Modules.Users.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Users.IntegrationTests.Users;

public sealed class SecureAccountTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_VoidThePassword_OfThisAccountOnly()
    {
        string password = NewValidPassword();
        Guid mine = await RegisterAsync(password);
        Guid other = await RegisterAsync(password);

        Result<SecureAccountResponse> result = await Sender.Send(new SecureAccountCommand(mine));

        // The test Keycloak has no mail server: the lock must hold all the same, and the answer must say so.
        result.IsSuccess.Should().BeTrue();
        result.Value.EmailSent.Should().BeFalse();
        (await CredentialTypesAsync(mine)).Should().NotContain("password");
        (await CredentialTypesAsync(other)).Should().Contain("password");
    }

    [Fact]
    public async Task Should_ReturnNotFound_ForAnUnknownUser()
    {
        var unknown = Guid.CreateVersion7();

        (await Sender.Send(new SecureAccountCommand(unknown))).Error.Should().Be(UserErrors.NotFound(unknown));
    }

    [Fact]
    public async Task Should_RefuseAnonymousCallers()
    {
        HttpResponseMessage response = await HttpClient.PostAsync(new Uri("users/my-profile/secure", UriKind.Relative), content: null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<Guid> RegisterAsync(string password)
    {
        Result<Guid> result = await Sender.Send(
            new RegisterUserCommand($"{Guid.CreateVersion7():N}@test.local", password, "Test", "Owner"));

        return result.Value;
    }

    private async Task<IReadOnlyList<string?>> CredentialTypesAsync(Guid userId)
    {
        string identityId = (await DbContext.Users.AsNoTracking().SingleAsync(u => u.Id == userId)).IdentityId;
        using HttpClient admin = await KeycloakTestRealm.SignInAsAdminAsync(KeycloakBaseAddress());
        JsonElement credentials = await admin.GetFromJsonAsync<JsonElement>(
            new Uri($"{KeycloakBaseAddress()}admin/realms/evently/users/{identityId}/credentials"));

        return [.. credentials.EnumerateArray().Select(c => c.GetProperty("type").GetString())];
    }
}
