using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Evently.Console.Api.IntegrationTests.Abstractions;
using FluentAssertions;
using Npgsql;

namespace Evently.Console.Api.IntegrationTests;

/// <summary>What a staff account, or whoever stole it, can take out of the platform.</summary>
#pragma warning disable CA1515
public sealed class PersonalDataAccessTests(ConsoleApiFactory factory) : BaseConsoleTest(factory)
#pragma warning restore CA1515
{
    private const string Statement = "console/fee-statements.csv?year=2026&month=3";

    private async Task<string> RevealPathAsync() => $"console/users/{await CreateUserAsync($"{Guid.NewGuid():N}@example.com")}/profile/reveal";

    private static Task<HttpResponseMessage> RequestAsync(HttpClient client, string scope = "fee-statement", string month = "3") =>
        client.PostAsJsonAsync(
            new Uri("console/security/approvals", UriKind.Relative),
            new { scope, parameters = new Dictionary<string, string> { ["year"] = "2026", ["month"] = month }, reason = Reason });

    private static async Task<Guid> RequestIdAsync(HttpClient client, string month = "3")
    {
        HttpResponseMessage response = await RequestAsync(client, month: month);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task ApproveAsync(Guid approvalId) =>
        (await PutAsync(Staff(out _), $"console/security/approvals/{approvalId}/approve")).StatusCode.Should().Be(HttpStatusCode.NoContent);

    [Fact]
    public async Task AProfile_IsMasked_UntilItIsRevealedWithAReason_AndThatIsLogged()
    {
        string email = $"linh.{Guid.NewGuid():N}@example.com";
        Guid userId = await CreateUserAsync(email);
        HttpClient client = Staff(out Guid staffId);

        string masked = await client.GetStringAsync(new Uri($"console/users/{userId}/profile", UriKind.Relative));
        masked.Should().NotContain(email).And.NotContain("Linh").And.NotContain("Tran");

        HttpResponseMessage revealed = await GetWithReasonAsync(client, $"console/users/{userId}/profile/reveal", "Khách gọi hỗ trợ, đã xác minh");
        revealed.StatusCode.Should().Be(HttpStatusCode.OK);
        (await revealed.Content.ReadAsStringAsync()).Should().Contain(email);

        (await QueryAsync<string>(
            $"SELECT action || '|' || outcome || '|' || scope || '|' || resource || '|' || reason AS \"Value\" FROM console.security_log WHERE staff_id = {staffId}"))
            .Should().Be($"Reveal|Granted|user-profile|ID={userId.ToString().ToUpperInvariant()}|Khách gọi hỗ trợ, đã xác minh");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("too short")]
    [InlineData("          \r\n        ")]
    public async Task WithoutAUsableReason_NothingIsShown(string? reason)
    {
        HttpResponseMessage response = await GetWithReasonAsync(Staff(out _), await RevealPathAsync(), reason);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await TitleAsync(response)).Should().Be("Console.ReasonRequired");
    }

    [Theory]
    [InlineData("2", 60)]
    [InlineData("1", 1)]
    public async Task AnOldSignInOrASingleFactor_IsAskedToSignInAgain(string acr, int minutes)
    {
        HttpClient client = Staff(out _, new TokenSpec(Guid.NewGuid()) { Acr = acr, SignInAge = TimeSpan.FromMinutes(minutes) });

        HttpResponseMessage response = await GetWithReasonAsync(client, await RevealPathAsync());

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Headers.WwwAuthenticate.ToString().Should().Contain("insufficient_user_authentication").And.Contain("max_age=\"900\"");
    }

    [Fact]
    public async Task TheDailyLimit_HoldsUnderParallelRequests_ThenLocksTheAccount_UntilAColleagueUnlocksIt()
    {
        string path = await RevealPathAsync();
        HttpClient client = Staff(out Guid staffId);

        HttpResponseMessage[] answers = await Task.WhenAll(
            Enumerable.Range(0, ConsoleApiFactory.RevealsPerDay + 1).Select(_ => GetWithReasonAsync(client, path)));
        answers.Count(a => a.StatusCode == HttpStatusCode.OK).Should().Be(ConsoleApiFactory.RevealsPerDay);
        (await TitleAsync(answers.Single(a => a.StatusCode != HttpStatusCode.OK))).Should().Be("Console.QuotaExceeded");

        (await TitleAsync(await GetWithReasonAsync(client, path))).Should().Be("Console.AccountLocked");
        HttpResponseMessage anything = await client.GetAsync(new Uri("console/organizations", UriKind.Relative));
        anything.StatusCode.Should().Be(HttpStatusCode.Forbidden, "a locked account gets nothing, although its token is still valid");
        (await PutAsync(client, $"console/security/staff/{staffId}/unlock")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        Factory.Emails.Sent.Should().Contain(m => m.Subject.Contains("locked") && m.TextBody.Contains(staffId.ToString()));

        (await PutAsync(Staff(out _), $"console/security/staff/{staffId}/unlock")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await GetWithReasonAsync(client, path)).StatusCode.Should().Be(HttpStatusCode.OK, "a colleague's unlock starts a new count");
    }

    [Fact]
    public async Task AnExport_NeedsAnotherPerson_AndTheApprovalWorksOnce()
    {
        HttpClient client = Staff(out Guid staffId);
        HttpResponseMessage unapproved = await GetWithReasonAsync(client, Statement);
        unapproved.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await TitleAsync(unapproved)).Should().Be("Console.ApprovalRequired");

        Guid approvalId = await RequestIdAsync(client);
        (await GetWithReasonAsync(client, Statement)).StatusCode.Should().Be(HttpStatusCode.Conflict, "asking is not approval");

        HttpResponseMessage own = await PutAsync(client, $"console/security/approvals/{approvalId}/approve");
        (await TitleAsync(own)).Should().Be("Console.OwnApproval");

        await ApproveAsync(approvalId);
        (await GetWithReasonAsync(client, "console/fee-statements.csv?year=2026&month=4")).StatusCode
            .Should().Be(HttpStatusCode.Conflict, "the approval names one month");
        (await GetWithReasonAsync(Staff(out _), Statement)).StatusCode
            .Should().Be(HttpStatusCode.Conflict, "the approval belongs to the person who asked");

        HttpResponseMessage[] downloads = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => GetWithReasonAsync(client, Statement)));
        downloads.Count(d => d.StatusCode == HttpStatusCode.OK).Should().Be(1, "one approval is one file, also under parallel requests");
        (await QueryAsync<int>(
            $"SELECT COUNT(*)::int AS \"Value\" FROM console.security_log WHERE staff_id = {staffId} AND action = 'Export' AND outcome = 'Granted' AND reference_id = {approvalId}"))
            .Should().Be(1);
        Factory.Emails.Sent.Should().Contain(m => m.Subject.Contains("exported") && m.TextBody.Contains(staffId.ToString()));
    }

    [Fact]
    public async Task ARepeatedParameter_CannotSmuggleAnotherMonthPastTheApproval()
    {
        HttpClient client = Staff(out _);
        await ApproveAsync(await RequestIdAsync(client));

        HttpResponseMessage response = await GetWithReasonAsync(client, Statement + "&month=4");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RejectedOrExpiredApprovals_DoNotWork()
    {
        HttpClient client = Staff(out _);
        Guid rejected = await RequestIdAsync(client, "5");
        HttpClient colleague = Staff(out _);
        (await PutAsync(colleague, $"console/security/approvals/{rejected}/reject")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await PutAsync(colleague, $"console/security/approvals/{rejected}/approve")).StatusCode.Should().Be(HttpStatusCode.NotFound, "it was decided");
        (await GetWithReasonAsync(client, "console/fee-statements.csv?year=2026&month=5")).StatusCode.Should().Be(HttpStatusCode.Conflict);

        Guid expired = await RequestIdAsync(client, "6");
        await ApproveAsync(expired);
        await ExecuteAsync($"UPDATE console.export_approvals SET expires_at_utc = now() - interval '1 minute' WHERE id = {expired}");
        (await GetWithReasonAsync(client, "console/fee-statements.csv?year=2026&month=6")).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task LockingAnAccount_VoidsWhatItAskedForAndWhatItApproved()
    {
        HttpClient asking = Staff(out _);
        HttpClient suspect = Staff(out Guid suspectId);
        (await suspect.GetAsync(new Uri("console/security/me", UriKind.Relative))).StatusCode.Should().Be(HttpStatusCode.OK);
        Guid approvalId = await RequestIdAsync(asking);
        (await PutAsync(suspect, $"console/security/approvals/{approvalId}/approve")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        // No recent second factor needed: stopping a thief must not wait for a code.
        HttpClient colleague = Staff(out _, new TokenSpec(Guid.NewGuid()) { SignInAge = TimeSpan.FromHours(3) });
        (await PutAsync(colleague, $"console/security/staff/{suspectId}/lock")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await suspect.GetAsync(new Uri("console/security/me", UriKind.Relative))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await GetWithReasonAsync(asking, Statement)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await PutAsync(colleague, $"console/security/staff/{suspectId}/unlock")).StatusCode
            .Should().Be(HttpStatusCode.Unauthorized, "giving access back does need a recent second factor");
        (await PutAsync(colleague, $"console/security/staff/{Guid.NewGuid()}/lock")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("user-profile", "3")]
    [InlineData("everything", "3")]
    [InlineData("fee-statement", " ")]
    public async Task OnlyARealExportOfOneFile_CanBeRequested(string scope, string month)
    {
        (await RequestAsync(Staff(out _), scope, month)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task TheSecurityLog_CannotBeRewritten_AndTheDatabaseRefusesASelfApproval()
    {
        HttpClient client = Staff(out Guid staffId);
        Guid approvalId = await RequestIdAsync(client, "7");

        Func<Task>[] tampering =
        [
            () => ExecuteAsync($"UPDATE console.security_log SET reason = 'x' WHERE staff_id = {staffId}"),
            () => ExecuteAsync($"DELETE FROM console.security_log WHERE staff_id = {staffId}"),
            () => ExecuteAsync($"TRUNCATE console.security_log"),
            () => ExecuteAsync($"UPDATE console.export_approvals SET decided_by = {staffId} WHERE id = {approvalId}")
        ];

        foreach (Func<Task> act in tampering)
        {
            await act.Should().ThrowAsync<PostgresException>();
        }
    }
}
