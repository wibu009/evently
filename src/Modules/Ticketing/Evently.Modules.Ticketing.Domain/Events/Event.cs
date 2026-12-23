using Evently.Common.Domain;
using Evently.Common.Domain.Refunds;

namespace Evently.Modules.Ticketing.Domain.Events;

public sealed class Event : Entity
{
    private Event() { }
    
    public Guid Id { get; private set; }

    /// <summary>Tenant (organizer) owning the event, replicated from the Events module.</summary>
    public Guid OrganizationId { get; private set; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public string Location { get; private set; }
    public DateTime StartAtUtc { get; private set; }
    public DateTime? EndAtUtc { get; private set; }
    public bool Canceled { get; private set; }
    public bool TakenDown { get; private set; }
    public string? TakedownNotice { get; private set; }

    /// <summary>Flagged by Evently's screening: visible, but nothing can be bought until staff clear it.</summary>
    public bool SalesHeldForReview { get; private set; }

    /// <summary>What buyers were promised, replicated from the Events module.</summary>
    public RefundPolicy RefundPolicy { get; private set; }

    /// <summary>When the event last moved by enough to free its earlier buyers from their purchase.</summary>
    public DateTime? RescheduledAtUtc { get; private set; }

    /// <summary>Until when those buyers get their money back on their own.</summary>
    public DateTime? RefundWindowUntilUtc { get; private set; }

    /// <summary>The start buyers counted on while the event has only moved by small steps since; null: the current start.</summary>
    public DateTime? PromisedStartUtc { get; private set; }

    /// <summary>A smaller move (a later door time) is no reason to undo a purchase.</summary>
    public static readonly TimeSpan SignificantMove = TimeSpan.FromHours(2);

    public static readonly TimeSpan RefundWindow = TimeSpan.FromDays(14);

    /// <summary>Canceled by the organizer or removed by Evently: every buyer gets their money back.</summary>
    public bool WillNotHappen => Canceled || TakenDown;

    /// <summary>Without an end time an event counts as over a day after its start.</summary>
    public bool HasEnded(DateTime utcNow) => utcNow >= (EndAtUtc ?? StartAtUtc.AddDays(1));

    /// <summary>Whether tickets can be sold, places that were given back included.</summary>
    public bool CanResell(DateTime utcNow) => !WillNotHappen && !HasEnded(utcNow);

    public void ChangeRefundPolicy(RefundPolicy policy) => RefundPolicy = policy;

    public void HoldSalesForReview() => SalesHeldForReview = true;

    public void ReleaseSalesAfterReview() => SalesHeldForReview = false;
    
    public static Event Create(
        Guid id,
        Guid organizationId,
        string title,
        string description,
        string location,
        DateTime startAtUtc,
        DateTime? endAtUtc,
        RefundPolicy refundPolicy = RefundPolicies.Default)
    {
        var @event = new Event
        {
            Id = id,
            OrganizationId = organizationId,
            Title = title,
            Description = description,
            Location = location,
            StartAtUtc = startAtUtc,
            EndAtUtc = endAtUtc,
            RefundPolicy = refundPolicy
        };

        return @event;
    }
    
    public void Reschedule(DateTime startAtUtc, DateTime? endAtUtc, DateTime utcNow)
    {
        if (startAtUtc == StartAtUtc && endAtUtc == EndAtUtc)
        {
            return;
        }

        DateTime promised = PromisedStartUtc ?? StartAtUtc;
        bool significant = (startAtUtc - promised).Duration() >= SignificantMove;
        if (significant)
        {
            RescheduledAtUtc = utcNow;
            RefundWindowUntilUtc = utcNow + RefundWindow < startAtUtc ? utcNow + RefundWindow : startAtUtc;
        }

        PromisedStartUtc = significant ? null : promised;
        StartAtUtc = startAtUtc;
        EndAtUtc = endAtUtc;

        RaiseDomainEvent(new EventRescheduledDomainEvent(Id, startAtUtc, endAtUtc) { OpensRefunds = significant });
    }

    public void UpdateDetails(string title, string description, string location)
    {
        Title = title;
        Description = description;
        Location = location;
    }

    public void Cancel()
    {
        if (Canceled)
        {
            return;
        }
        
        Canceled = true;
        
        RaiseDomainEvent(new EventCanceledDomainEvent(Id));
    }

    /// <summary>Stops all sales and transfers. Returns false when the event was already taken down.</summary>
    public bool TakeDown(string? notice)
    {
        if (TakenDown)
        {
            return false;
        }

        TakenDown = true;
        TakedownNotice = string.IsNullOrWhiteSpace(notice) ? null : notice.Trim();

        return true;
    }
    
    public void PaymentsRefunded()
    {
        RaiseDomainEvent(new EventPaymentsRefundedDomainEvent(Id));
    }
    
    public void TicketsArchived()
    {
        RaiseDomainEvent(new EventTicketsArchivedDomainEvent(Id));
    }
}
