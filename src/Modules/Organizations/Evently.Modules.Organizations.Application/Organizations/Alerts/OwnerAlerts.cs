using System.Globalization;
using System.Net.Mail;
using Evently.Common.Application.Email;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Domain.Organizations;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Organizations.Application.Organizations.Alerts;

/// <summary>Bound from <c>Organizations:Alerts</c>.</summary>
public sealed class OwnerAlertOptions
{
    /// <summary>Where the links in the emails to owners point.</summary>
    public string StudioUrl { get; init; } = "http://localhost:5174";
}

/// <summary>
/// Emails to every owner of an organization about changes a thief would make. They go to the address each owner was invited
/// with, so changing the address of a stolen account does not silence them.
/// </summary>
public sealed class OwnerAlerts(IEmailSender emailSender, IOptions<OwnerAlertOptions> options)
{
    internal async Task SendAsync(
        Organization organization,
        string subject,
        string message,
        string page,
        IEnumerable<string>? alsoTo,
        CancellationToken cancellationToken)
    {
        string link = $"{options.Value.StudioUrl.TrimEnd('/')}/{page}";
        string body = $"""
            {message}

            Organization: {organization.Name}
            Check it in Studio: {link}

            Was it you or somebody you know? Then there is nothing to do.
            If not, undo it in Studio, change your password and tell the other owners.
            """;

        IEnumerable<string> recipients = organization.Members
            .Where(m => m.Role == OrganizationRole.Owner && m.UserId is not null)
            .Select(m => m.Email)
            .Concat(alsoTo ?? [])
            .Distinct(StringComparer.OrdinalIgnoreCase);

        int sent = 0;
        Exception? lastFailure = null;
        foreach (string recipient in recipients)
        {
            try
            {
                await emailSender.SendAsync(new EmailMessage(recipient, subject, body), cancellationToken);
                sent++;
            }
            catch (Exception exception) when (exception is SmtpException or FormatException)
            {
                // One dead mailbox must not keep the others from hearing about it, nor make them get the same email again.
                lastFailure = exception;
            }
        }

        if (sent == 0 && lastFailure is not null)
        {
            throw new InvalidOperationException("No owner could be reached by email.", lastFailure);
        }
    }

    internal static string At(DateTime utc) => $"{utc.ToString("d MMMM yyyy, HH:mm", CultureInfo.InvariantCulture)} UTC";
}
