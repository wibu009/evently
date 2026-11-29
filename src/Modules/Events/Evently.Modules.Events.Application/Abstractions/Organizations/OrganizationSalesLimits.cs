using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Abstractions.Organizations;

/// <summary>Where an event's organization stands against the unverified limits and the seller requirements.</summary>
/// <param name="SellerReady">The organization has a legal seller profile and accepted the current seller agreement.</param>
/// <param name="EventHasPaidTiers">At least one tier of the event costs money.</param>
public sealed record OrganizationSalesSnapshot(
    OrganizationStatus Status,
    int OtherLiveEvents,
    decimal EventCapacity,
    bool SellerReady = true,
    bool EventHasPaidTiers = false);

public interface IOrganizationSalesSnapshotReader
{
    Task<OrganizationSalesSnapshot?> ForEventAsync(Guid eventId, CancellationToken cancellationToken);
}

public static class OrganizationSalesLimits
{
    /// <summary>Checks publishing the event, or adding <paramref name="additionalCapacity"/> tickets to it.</summary>
    public static Result Check(OrganizationSalesSnapshot snapshot, bool publishing, decimal additionalCapacity = 0)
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

        if (snapshot.Status == OrganizationStatus.Verified)
        {
            return Result.Success();
        }

        if (publishing && snapshot.OtherLiveEvents >= UnverifiedOrganizationLimits.MaxLiveEvents)
        {
            return Result.Failure(OrganizationErrors.UnverifiedLiveEventLimit);
        }

        return snapshot.EventCapacity + additionalCapacity > UnverifiedOrganizationLimits.MaxCapacityPerEvent
            ? Result.Failure(OrganizationErrors.UnverifiedCapacityLimit)
            : Result.Success();
    }
}
