using System.Collections.Concurrent;
using System.Diagnostics;
using Evently.Common.Application.Email;

namespace Evently.Modules.Organizations.IntegrationTests.Abstractions;

internal sealed class RecordingEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        _sent.Enqueue(message);
        return Task.CompletedTask;
    }

    /// <summary>The outbox sends the emails a few seconds after the change.</summary>
    internal async Task<IReadOnlyList<EmailMessage>> WaitForAsync(string organizationName, string subject, int count)
    {
        var clock = Stopwatch.StartNew();
        while (true)
        {
            EmailMessage[] found = [.. _sent.Where(m => m.Subject == subject && m.TextBody.Contains(organizationName, StringComparison.Ordinal))];
            if (found.Length >= count || clock.Elapsed > TimeSpan.FromSeconds(40))
            {
                return found;
            }

            await Task.Delay(250);
        }
    }
}
