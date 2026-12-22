using Evently.Common.Application.Email;
using Microsoft.Extensions.Options;

namespace Evently.Console.Api.Security;

/// <summary>
/// Tells a mailbox outside the Console what happened, so a takeover is noticed by someone other than the thief. A mail that
/// cannot be sent never blocks a lock or hides an access: the security log already has the entry.
/// </summary>
internal sealed class SecurityAlerts(IEmailSender emailSender, IOptions<ConsoleOptions> options, ILogger<SecurityAlerts> logger)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    public Task SendAsync(string subject, AccessAttempt attempt) =>
        SendAsync(subject, $"Staff account: {attempt.StaffId}\nScope: {attempt.Scope}\nResource: {attempt.Resource}\nReason given: {attempt.Reason}");

    public async Task SendAsync(string subject, string details)
    {
        string mailbox = options.Value.DataProtection.AlertEmail;
        if (string.IsNullOrWhiteSpace(mailbox))
        {
            return;
        }

        try
        {
            // Not tied to the request: closing the browser must not suppress the alert.
            using var timeout = new CancellationTokenSource(Timeout);
            await emailSender.SendAsync(
                new EmailMessage(mailbox, $"[Evently Console] {subject}", $"{details}\n\nSee Security in the Console. If this was not expected, lock the account."),
                timeout.Token);
        }
#pragma warning disable CA1031 // Alerting is best effort by design (see the summary).
        catch (Exception exception)
#pragma warning restore CA1031
        {
            logger.LogError(exception, "Security alert could not be sent: {Subject}", subject);
        }
    }
}
