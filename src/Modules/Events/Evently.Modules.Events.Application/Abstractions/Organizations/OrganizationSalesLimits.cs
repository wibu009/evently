using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Abstractions.Organizations;

/// <summary>Where an organization (and optionally one of its events) stands against the sales limits.</summary>
/// <param name="OtherLiveEvents">Events on sale now, not counting the event of the snapshot.</param>
/// <param name="EventPaidValue">Face value of the event's paid tiers (price × quantity).</param>
/// <param name="EventCurrency">Currency the event sells in; null for a snapshot without an event.</param>
/// <param name="CompletedPaidEvents">Paid events of the organization that ran to the end (not canceled or taken down).</param>
/// <param name="SellerReady">The organization has a legal seller profile and accepted the current seller agreement.</param>
/// <param name="EventHasPaidTiers">At least one tier of the event costs money.</param>
/// <param name="MaxTicketPrice">Highest tier price of the event (content screening).</param>
/// <param name="VerificationRequestedAtUtc">When an owner asked Evently to verify the organization, if pending.</param>
public sealed record OrganizationSalesSnapshot(
    Guid OrganizationId,
    OrganizationStatus Status,
    int OtherLiveEvents,
    decimal EventPaidValue,
    string? EventCurrency,
    int CompletedPaidEvents,
    bool SellerReady = true,
    bool EventHasPaidTiers = false,
    decimal MaxTicketPrice = 0,
    DateTime? VerificationRequestedAtUtc = null,
    string? SellerCountryCode = null)
{
    public SalesLevel Level => UnverifiedOrganizationLimits.LevelOf(Status, CompletedPaidEvents);
}

public interface IOrganizationSalesSnapshotReader
{
    Task<OrganizationSalesSnapshot?> ForEventAsync(Guid eventId, CancellationToken cancellationToken);

    Task<OrganizationSalesSnapshot?> ForOrganizationAsync(Guid organizationId, CancellationToken cancellationToken);
}

public static class OrganizationSalesLimits
{
    /// <summary>
    /// Checks publishing the event, or adding a tier worth <paramref name="additionalPaidValue"/> (price × quantity,
    /// in <paramref name="currency"/>) to it. Free tiers add nothing.
    /// </summary>
    public static Result Check(OrganizationSalesSnapshot snapshot, bool publishing, decimal additionalPaidValue = 0, string? currency = null)
    {
        if (snapshot.Status == OrganizationStatus.Suspended)
        {
            return Result.Failure(OrganizationErrors.Suspended);
        }

        // Evently is a marketplace, not the seller: nobody pays for a ticket until the legal seller is on record.
        if (publishing && snapshot.EventHasPaidTiers && !snapshot.SellerReady)
        {
            return Result.Failure(OrganizationErrors.SellerNotReady);
        }

        SalesLevel level = snapshot.Level;
        if (level == SalesLevel.Verified)
        {
            return Result.Success();
        }

        int maxLive = UnverifiedOrganizationLimits.MaxLiveEventsFor(level);
        if (publishing && snapshot.OtherLiveEvents >= maxLive)
        {
            return Result.Failure(OrganizationErrors.LiveEventLimit(maxLive));
        }

        string? valueCurrency = snapshot.EventCurrency ?? currency;
        if (valueCurrency is null)
        {
            return Result.Success();
        }

        decimal max = UnverifiedOrganizationLimits.MaxPaidValuePerEvent(level, valueCurrency);
        decimal total = snapshot.EventPaidValue + Math.Max(additionalPaidValue, 0);

        return total > max
            ? Result.Failure(OrganizationErrors.PaidValueLimit(max, Math.Max(max - snapshot.EventPaidValue, 0), valueCurrency))
            : Result.Success();
    }
}
