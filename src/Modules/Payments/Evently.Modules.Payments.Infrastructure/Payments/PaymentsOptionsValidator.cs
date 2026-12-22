using System.Text.RegularExpressions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Payments.Infrastructure.Payments;

internal sealed partial class PaymentsOptionsValidator(IHostEnvironment environment) : IValidateOptions<PaymentsOptions>
{
    public ValidateOptionsResult Validate(string? name, PaymentsOptions options)
    {
        List<string> failures = [];
        bool isDevelopment = environment.IsDevelopment();

        if (!string.IsNullOrWhiteSpace(options.Vault.MasterKeyBase64))
        {
            try
            {
                byte[] decoded = Convert.FromBase64String(options.Vault.MasterKeyBase64.Trim());
                if (decoded.Length != 32)
                {
                    failures.Add("Payments:Vault:MasterKeyBase64 must decode to 32 bytes (256-bit AES key).");
                }
            }
            catch (FormatException)
            {
                failures.Add("Payments:Vault:MasterKeyBase64 must be a valid base64 string.");
            }
        }
        else if (!isDevelopment)
        {
            failures.Add("Payments:Vault:MasterKeyBase64 is required outside Development.");
        }

        // The internal API can refund and cancel any order: outside Development it needs a real secret, never the
        // key that ships in the repository.
        if (!isDevelopment &&
            (string.IsNullOrWhiteSpace(options.InternalApiKey) ||
             options.InternalApiKey == PaymentsOptions.DevelopmentInternalApiKey ||
             options.InternalApiKey.Length < PaymentsOptions.MinInternalApiKeyLength))
        {
            failures.Add($"Payments:InternalApiKey must be a secret of at least {PaymentsOptions.MinInternalApiKeyLength} characters outside Development (the built-in development key is refused).");
        }

        if (!isDevelopment && options.ConnectionChangeCooldownHours < PaymentsOptions.MinConnectionChangeHours)
        {
            failures.Add($"Payments:ConnectionChangeCooldownHours must be at least {PaymentsOptions.MinConnectionChangeHours} outside Development: owners need the time to stop a gateway they did not add.");
        }

        if (options.Provider == PaymentProvider.Fake)
        {
            if (!isDevelopment)
            {
                failures.Add($"The fake payment gateway is only allowed in Development (current: {environment.EnvironmentName}). Configure Payments:Provider=Stripe.");
            }

            return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
        }

        StripeSettings stripe = options.Stripe;

        if (options.StripeConnect.Enabled && !isDevelopment && !options.StripeConnect.WebhookSecret.StartsWith("whsec_", StringComparison.Ordinal))
        {
            failures.Add("Payments:StripeConnect:WebhookSecret (whsec_...) is required when Stripe Connect is enabled outside Development.");
        }

        if (!SecretKeyPattern().IsMatch(stripe.SecretKey))
        {
            failures.Add("Payments:Stripe:SecretKey must be a Stripe secret or restricted key (sk_test_/sk_live_/rk_test_/rk_live_).");
        }

        if (!PublishableKeyPattern().IsMatch(stripe.PublishableKey))
        {
            failures.Add("Payments:Stripe:PublishableKey must be a Stripe publishable key (pk_test_/pk_live_).");
        }

        bool secretIsTest = stripe.SecretKey.Contains("_test_", StringComparison.Ordinal);
        bool publishableIsTest = stripe.PublishableKey.Contains("_test_", StringComparison.Ordinal);
        if (failures.Count == 0 && secretIsTest != publishableIsTest)
        {
            failures.Add("The Stripe secret and publishable keys belong to different modes (test vs live).");
        }

        if (!string.IsNullOrEmpty(stripe.WebhookSecret) && !stripe.WebhookSecret.StartsWith("whsec_", StringComparison.Ordinal))
        {
            failures.Add("Payments:Stripe:WebhookSecret must be a Stripe webhook signing secret (whsec_...).");
        }

        if (isDevelopment)
        {
            if (failures.Count == 0 && !secretIsTest)
            {
                failures.Add("Live Stripe keys are refused in Development. Use test-mode keys locally.");
            }
        }
        else
        {
            if (string.IsNullOrEmpty(stripe.WebhookSecret))
            {
                failures.Add("Payments:Stripe:WebhookSecret is required outside Development.");
            }

            if (secretIsTest && !stripe.AllowTestKeysOutsideDevelopment)
            {
                failures.Add($"Test-mode Stripe keys in {environment.EnvironmentName} require Payments:Stripe:AllowTestKeysOutsideDevelopment=true.");
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    [GeneratedRegex("^(sk|rk)_(test|live)_[A-Za-z0-9]{10,}$")]
    private static partial Regex SecretKeyPattern();

    [GeneratedRegex("^pk_(test|live)_[A-Za-z0-9]{10,}$")]
    private static partial Regex PublishableKeyPattern();
}
