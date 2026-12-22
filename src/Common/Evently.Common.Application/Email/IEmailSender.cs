namespace Evently.Common.Application.Email;

public sealed record EmailMessage(string To, string Subject, string TextBody);

/// <summary>Transactional email. SMTP when <c>Email:Smtp:Host</c> is configured (Mailpit in development), otherwise dropped with a warning.</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
