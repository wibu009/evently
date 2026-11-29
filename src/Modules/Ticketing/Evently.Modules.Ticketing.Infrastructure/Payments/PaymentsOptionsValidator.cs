using System.Text.RegularExpressions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Infrastructure.Payments;

/// <summary>
/// Fails application startup on any unsafe payment configuration, instead of discovering it
/// on the first real customer:
/// <list type="bullet">
/// <item>The fake gateway only exists in Development.</item>
/// <item>Stripe keys must be well-formed and from the same mode (test/live).</item>
/// <item>Outside Development a webhook secret is mandatory and test keys need an explicit opt-in.</item>
/// <item>Development refuses live keys, so local runs can never move real money.</item>
/// <item>When a vault KEK is supplied (or required outside Development), it must decode to 32 bytes.</item>
/// </list>
/// </summary>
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
                    failures.Add("Ticketing:Payments:Vault:MasterKeyBase64 must decode to 32 bytes (256-bit AES key).");
                }
            }
            catch (FormatException)
            {
                failures.Add("Ticketing:Payments:Vault:MasterKeyBase64 must be a valid base64 string.");
            }
        }
        else if (!isDevelopment)
        {
            // Organizers can connect their own gateways in every environment, so their secrets always need a real key.
            failures.Add("Ticketing:Payments:Vault:MasterKeyBase64 is required outside Development.");
        }

        if (options.Provider == PaymentProvider.Fake)
        {
            if (!isDevelopment)
            {
                failures.Add($"The fake payment gateway is only allowed in Development (current: {environment.EnvironmentName}). Configure Ticketing:Payments:Provider=Stripe.");
            }

            return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
        }

        StripeSettings stripe = options.Stripe;

        if (options.StripeConnect.Enabled && !isDevelopment && !options.StripeConnect.WebhookSecret.StartsWith("whsec_", StringComparison.Ordinal))
        {
            failures.Add("Ticketing:Payments:StripeConnect:WebhookSecret (whsec_...) is required when Stripe Connect is enabled outside Development.");
        }

        if (!SecretKeyPattern().IsMatch(stripe.SecretKey))
        {
            failures.Add("Ticketing:Payments:Stripe:SecretKey must be a Stripe secret or restricted key (sk_test_/sk_live_/rk_test_/rk_live_).");
        }

        if (!PublishableKeyPattern().IsMatch(stripe.PublishableKey))
        {
            failures.Add("Ticketing:Payments:Stripe:PublishableKey must be a Stripe publishable key (pk_test_/pk_live_).");
        }

        bool secretIsTest = stripe.SecretKey.Contains("_test_", StringComparison.Ordinal);
        bool publishableIsTest = stripe.PublishableKey.Contains("_test_", StringComparison.Ordinal);
        if (failures.Count == 0 && secretIsTest != publishableIsTest)
        {
            failures.Add("The Stripe secret and publishable keys belong to different modes (test vs live).");
        }

        if (!string.IsNullOrEmpty(stripe.WebhookSecret) && !stripe.WebhookSecret.StartsWith("whsec_", StringComparison.Ordinal))
        {
            failures.Add("Ticketing:Payments:Stripe:WebhookSecret must be a Stripe webhook signing secret (whsec_...).");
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
                failures.Add("Ticketing:Payments:Stripe:WebhookSecret is required outside Development.");
            }

            if (secretIsTest && !stripe.AllowTestKeysOutsideDevelopment)
            {
                failures.Add($"Test-mode Stripe keys in {environment.EnvironmentName} require Ticketing:Payments:Stripe:AllowTestKeysOutsideDevelopment=true.");
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    [GeneratedRegex("^(sk|rk)_(test|live)_[A-Za-z0-9]{10,}$")]
    private static partial Regex SecretKeyPattern();

    [GeneratedRegex("^pk_(test|live)_[A-Za-z0-9]{10,}$")]
    private static partial Regex PublishableKeyPattern();
}
