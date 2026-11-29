using System.Net;
using System.Net.Mail;
using Evently.Common.Application.Email;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Evently.Common.Infrastructure.Email;

public sealed class SmtpOptions
{
    public string? Host { get; init; }

    public int Port { get; init; } = 25;

    public bool EnableSsl { get; init; }

    public string? UserName { get; init; }

    public string? Password { get; init; }

    public string From { get; init; } = "Evently <no-reply@evently.local>";
}

internal sealed class SmtpEmailSender(IOptions<SmtpOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        SmtpOptions smtp = options.Value;

        using var client = new SmtpClient(smtp.Host, smtp.Port) { EnableSsl = smtp.EnableSsl };
        if (!string.IsNullOrEmpty(smtp.UserName))
        {
            client.Credentials = new NetworkCredential(smtp.UserName, smtp.Password);
        }

        using var mail = new MailMessage { From = new MailAddress(smtp.From), Subject = message.Subject, Body = message.TextBody };
        mail.To.Add(message.To);

        await client.SendMailAsync(mail, cancellationToken);

        logger.LogInformation("Email {Subject} sent to {Recipient}", message.Subject, message.To);
    }
}

internal sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Email (not sent, no SMTP configured) {Subject} to {Recipient}: {Body}", message.Subject, message.To, message.TextBody);

        return Task.CompletedTask;
    }
}
