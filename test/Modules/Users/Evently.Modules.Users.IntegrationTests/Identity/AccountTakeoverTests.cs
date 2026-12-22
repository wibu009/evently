using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Evently.Modules.Users.IntegrationTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Users.IntegrationTests.Identity;

/// <summary>
/// Somebody who has the password of an account, and nothing else, must not be able to keep the account: no authenticator of
/// their own, no other email address, no removal of the owner's authenticator.
/// </summary>
public sealed partial class AccountTakeoverTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string Storefront = "evently-public-client";
    private const string Studio = "evently-studio";
    private const string AccountPages = "account-console";

    [Theory]
    [InlineData(Storefront, "CONFIGURE_TOTP")]
    [InlineData(AccountPages, "CONFIGURE_TOTP")]
    [InlineData(AccountPages, "UPDATE_EMAIL")]
    [InlineData(AccountPages, "webauthn-register")]
    [InlineData(Studio, null)]
    public async Task PasswordAlone_CannotEnrolOrChangeTheAddress_WhenTheAccountHasNoAuthenticator(string client, string? action)
    {
        (string email, string password) = await CreateAccountAsync(withAuthenticator: false);

        string page = await SignInAsync(client, action, email, password);

        // The test Keycloak has no mail server, so the gate cannot send its link. What matters: it does not let go.
        OffersAChange(page).Should().BeFalse("the change has to be confirmed from the mailbox");
        AsksForTheCode(page).Should().BeFalse();
    }

    [Theory]
    [InlineData(Storefront, "CONFIGURE_TOTP")]
    [InlineData(Storefront, "UPDATE_EMAIL")]
    [InlineData(AccountPages, "CONFIGURE_TOTP")]
    [InlineData(AccountPages, "UPDATE_EMAIL")]
    [InlineData(AccountPages, "UPDATE_PASSWORD")]
    [InlineData(AccountPages, "delete_credential")]
    [InlineData(Studio, null)]
    public async Task PasswordAlone_IsAskedForTheCode_WhenTheAccountHasAnAuthenticator(string client, string? action)
    {
        (string email, string password) = await CreateAccountAsync(withAuthenticator: true);

        string page = await SignInAsync(client, action, email, password);

        AsksForTheCode(page).Should().BeTrue();
        OffersAChange(page).Should().BeFalse();
    }

    [Fact]
    public async Task TheMailboxAlone_CannotReplaceTheAuthenticator()
    {
        using HttpClient admin = await KeycloakTestRealm.SignInAsAdminAsync(KeycloakBaseAddress());
        JsonElement realm = await admin.GetFromJsonAsync<JsonElement>(new Uri($"{KeycloakBaseAddress()}admin/realms/evently"));
        string recovery = Uri.EscapeDataString(realm.GetProperty("resetCredentialsFlow").GetString()!);

        JsonElement steps = await admin.GetFromJsonAsync<JsonElement>(
            new Uri($"{KeycloakBaseAddress()}admin/realms/evently/authentication/flows/{recovery}/executions"));

        // In the order they run: the link, the code of an account that has one, and only then the new password.
        steps.EnumerateArray()
            .Where(s => s.TryGetProperty("providerId", out _))
            .Select(s => s.GetProperty("providerId").GetString())
            .Should().Equal(
                "reset-credentials-choose-user", "reset-credential-email", "conditional-user-configured", "auth-otp-form", "reset-password");
    }

    [Fact]
    public async Task ChangesOfAnAccount_AreAnnounced()
    {
        using HttpClient admin = await KeycloakTestRealm.SignInAsAdminAsync(KeycloakBaseAddress());

        JsonElement realm = await admin.GetFromJsonAsync<JsonElement>(new Uri($"{KeycloakBaseAddress()}admin/realms/evently"));

        realm.GetProperty("eventsListeners").EnumerateArray().Select(l => l.GetString()).Should().Contain("evently-account-alerts");
    }

    private static bool AsksForTheCode(string page) => page.Contains("name=\"otp\"", StringComparison.Ordinal);

    private static bool OffersAChange(string page) =>
        page.Contains("name=\"totpSecret\"", StringComparison.Ordinal)
        || page.Contains("name=\"email\"", StringComparison.Ordinal)
        || page.Contains("name=\"password-new\"", StringComparison.Ordinal)
        || page.Contains("name=\"attestationObject\"", StringComparison.Ordinal);

    private async Task<(string Email, string Password)> CreateAccountAsync(bool withAuthenticator)
    {
        string email = $"{Guid.CreateVersion7():N}@test.local";
        string password = NewValidPassword();
        List<object> credentials = [new { type = "password", value = password, temporary = false }];
        if (withAuthenticator)
        {
            credentials.Add(new
            {
                type = "otp",
                userLabel = "phone",
                secretData = JsonSerializer.Serialize(new { value = Guid.NewGuid().ToString("N") }),
                credentialData = """{"subType":"totp","digits":6,"counter":0,"period":30,"algorithm":"HmacSHA1"}"""
            });
        }

        using HttpClient admin = await KeycloakTestRealm.SignInAsAdminAsync(KeycloakBaseAddress());
        HttpResponseMessage created = await admin.PostAsJsonAsync(
            new Uri($"{KeycloakBaseAddress()}admin/realms/evently/users"),
            new { username = email, email, emailVerified = true, enabled = true, firstName = "Test", lastName = "Owner", credentials });
        created.EnsureSuccessStatusCode();

        return (email, password);
    }

    /// <summary>Opens the sign-in page like a browser, posts the password and returns the page that follows.</summary>
    private async Task<string> SignInAsync(string client, string? action, string email, string password)
    {
        string redirect = client switch
        {
            Studio => "http://localhost:3001/",
            Storefront => "http://localhost:3000/",
            _ => $"{KeycloakBaseAddress()}realms/evently/account/"
        };
        string start = $"{KeycloakBaseAddress()}realms/evently/protocol/openid-connect/auth?client_id={client}" +
                       $"&redirect_uri={Uri.EscapeDataString(redirect)}&response_type=code&scope=openid" +
                       "&code_challenge=E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM&code_challenge_method=S256" +
                       (action is null ? string.Empty : $"&kc_action={action}");

        // Keycloak marks its cookies Secure, which .NET would not send back over http.
        using HttpClientHandler handler = new() { UseCookies = false, AllowAutoRedirect = false, CheckCertificateRevocationList = true };
        using HttpClient browser = new(handler);
        Dictionary<string, string> cookies = [];

        string signInPage = await SendAsync(browser, cookies, HttpMethod.Get, start, null);
        string target = WebUtility.HtmlDecode(FormAction().Match(signInPage).Groups[1].Value).Replace("\\/", "/", StringComparison.Ordinal);
        target.Should().StartWith("http", "the sign-in page has a form");

        return await SendAsync(browser, cookies, HttpMethod.Post, target, new Dictionary<string, string> { ["username"] = email, ["password"] = password });
    }

    private async Task<string> SendAsync(HttpClient browser, Dictionary<string, string> cookies, HttpMethod method, string url, Dictionary<string, string>? form)
    {
        for (int hop = 0; hop < 10; hop++)
        {
            using HttpRequestMessage request = new(method, url);
            request.Headers.TryAddWithoutValidation("Cookie", string.Join("; ", cookies.Select(c => $"{c.Key}={c.Value}")));
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));
            request.Content = form is null ? null : new FormUrlEncodedContent(form);

            using HttpResponseMessage response = await browser.SendAsync(request);
            if (response.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? values))
            {
                foreach (string[] cookie in values.Select(v => v.Split(';')[0].Split('=', 2)))
                {
                    cookies[cookie[0]] = cookie[1];
                }
            }

            if (response.Headers.Location is not { } next)
            {
                return await response.Content.ReadAsStringAsync();
            }

            Uri absolute = new(new Uri(url), next);
            if (!absolute.AbsoluteUri.StartsWith(KeycloakBaseAddress(), StringComparison.Ordinal))
            {
                throw new InvalidOperationException("The password alone completed the sign-in.");
            }

            (method, url, form) = (HttpMethod.Get, absolute.AbsoluteUri, null);
        }

        throw new InvalidOperationException("Too many redirects.");
    }

    [GeneratedRegex("<form[^>]*action=\"([^\"]+)\"")]
    private static partial Regex FormAction();
}
