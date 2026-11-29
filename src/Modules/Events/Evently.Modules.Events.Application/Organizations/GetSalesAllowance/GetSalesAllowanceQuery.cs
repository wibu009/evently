using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Organizations.GetSalesAllowance;

/// <summary>
/// What the organization may still put on sale, so Studio can show it up front (a counter in the tier editor)
/// instead of refusing a save afterwards.
/// </summary>
/// <param name="EventId">Optional event: also returns that event's paid value and what is left for it.</param>
/// <param name="Currency">Currency to express the per-event value in when the event has no paid tier yet.</param>
public sealed record GetSalesAllowanceQuery(Guid ActorId, Guid OrganizationId, Guid? EventId, string? Currency)
    : IQuery<SalesAllowanceResponse>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageEvents;
}

/// <param name="Level">Starter, Established or Verified.</param>
/// <param name="Unlimited">Verified organizations have no sales limits.</param>
/// <param name="MaxPaidValuePerEvent">Face value of paid tickets one event may put on sale (null when unlimited).</param>
/// <param name="RemainingPaidValue">What is left for <see cref="GetSalesAllowanceQuery.EventId"/>, when given.</param>
/// <param name="NextLevel">The level that comes next, if any.</param>
/// <param name="CompletedPaidEventsToNextLevel">Completed paid events still needed to grow without staff (0 when not applicable).</param>
public sealed record SalesAllowanceResponse(
    string Level,
    bool Unlimited,
    int? MaxLiveEvents,
    int LiveEvents,
    string Currency,
    decimal? MaxPaidValuePerEvent,
    decimal? EventPaidValue,
    decimal? RemainingPaidValue,
    string? NextLevel,
    int CompletedPaidEventsToNextLevel,
    decimal? NextLevelMaxPaidValuePerEvent,
    DateTime? VerificationRequestedAtUtc);

internal sealed class GetSalesAllowanceQueryHandler(IOrganizationSalesSnapshotReader snapshotReader)
    : IQueryHandler<GetSalesAllowanceQuery, SalesAllowanceResponse>
{
    public async Task<Result<SalesAllowanceResponse>> Handle(GetSalesAllowanceQuery request, CancellationToken cancellationToken)
    {
        OrganizationSalesSnapshot? snapshot = request.EventId is { } eventId
            ? await snapshotReader.ForEventAsync(eventId, cancellationToken)
            : await snapshotReader.ForOrganizationAsync(request.OrganizationId, cancellationToken);

        if (snapshot is null || snapshot.OrganizationId != request.OrganizationId)
        {
            return request.EventId is { } missing
                ? Result.Failure<SalesAllowanceResponse>(EventErrors.NotFound(missing))
                : Result.Failure<SalesAllowanceResponse>(OrganizationErrors.NotFound(request.OrganizationId));
        }

        // Vietnamese sellers think in VND; everyone else sees the USD figures unless they ask for a currency.
        string fallback = string.Equals(snapshot.SellerCountryCode, "VN", StringComparison.OrdinalIgnoreCase) ? "VND" : "USD";
        string currency = (snapshot.EventCurrency ?? request.Currency ?? fallback).Trim().ToUpperInvariant();
        SalesLevel level = snapshot.Level;
        // With an event, this counts the other events on sale (the one being edited is not part of the limit check).
        int liveEvents = snapshot.OtherLiveEvents;

        if (level == SalesLevel.Verified)
        {
            return new SalesAllowanceResponse(
                level.ToString(), true, null, liveEvents, currency, null,
                request.EventId is null ? null : snapshot.EventPaidValue, null, null, 0, null, null);
        }

        decimal max = UnverifiedOrganizationLimits.MaxPaidValuePerEvent(level, currency);
        decimal? eventValue = request.EventId is null ? null : snapshot.EventPaidValue;
        decimal? remaining = eventValue is null ? null : Math.Max(max - eventValue.Value, 0);
        bool starter = level == SalesLevel.Starter;

        return new SalesAllowanceResponse(
            level.ToString(),
            false,
            UnverifiedOrganizationLimits.MaxLiveEventsFor(level),
            liveEvents,
            currency,
            max,
            eventValue,
            remaining,
            starter ? nameof(SalesLevel.Established) : nameof(SalesLevel.Verified),
            starter ? Math.Max(UnverifiedOrganizationLimits.CompletedPaidEventsToEstablish - snapshot.CompletedPaidEvents, 0) : 0,
            starter ? UnverifiedOrganizationLimits.MaxPaidValuePerEvent(SalesLevel.Established, currency) : null,
            snapshot.VerificationRequestedAtUtc);
    }
}
