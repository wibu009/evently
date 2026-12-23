using System.Collections.Concurrent;
using Evently.Common.Application.Email;

namespace Evently.Modules.Ticketing.IntegrationTests.Abstractions;

/// <summary>Keeps what would have been sent, so tests can read what people are told.</summary>
internal sealed class RecordingEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    public IReadOnlyCollection<EmailMessage> Sent => _sent;

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        _sent.Enqueue(message);
        return Task.CompletedTask;
    }
}
