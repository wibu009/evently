using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Evently.Common.Infrastructure.Email;

/// <summary>Emails carry addresses, claim links and security alerts: outside Development they only leave over TLS.</summary>
internal sealed class SmtpOptionsValidator(IHostEnvironment environment) : IValidateOptions<SmtpOptions>
{
    public ValidateOptionsResult Validate(string? name, SmtpOptions options) =>
        environment.IsDevelopment() || string.IsNullOrWhiteSpace(options.Host) || options.EnableSsl
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail("Email:Smtp:EnableSsl must be true outside Development.");
}
