using Evently.Common.Domain.Money;

namespace Evently.Modules.Events.Domain.Payments;

/// <summary>
/// What the Events module needs to know about an organization's payment gateways (owned by the Payments module):
/// whether tickets in a currency can be paid for. No credentials, no account details.
/// </summary>
public sealed class PaymentConnectionReplica
{
    /// <summary>The value of the Payments module's <c>Active</c> status in its integration event.</summary>
    public const int ActiveStatus = 1;

    private PaymentConnectionReplica()
    {
    }

    public Guid Id { get; private init; }

    public Guid OrganizationId { get; private set; }

    public int Status { get; private set; }

    /// <summary>Comma-separated currency codes.</summary>
    public string SupportedCurrencies { get; private set; } = string.Empty;

    public DateTime ChangedAtUtc { get; private set; }

    public static PaymentConnectionReplica Create(
        Guid id,
        Guid organizationId,
        int status,
        string supportedCurrencies,
        DateTime changedAtUtc) =>
        new()
        {
            Id = id,
            OrganizationId = organizationId,
            Status = status,
            SupportedCurrencies = supportedCurrencies,
            ChangedAtUtc = changedAtUtc
        };

    public bool Accepts(string currency) =>
        SupportedCurrencies
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(c => Currencies.AreSame(c, currency));
}
