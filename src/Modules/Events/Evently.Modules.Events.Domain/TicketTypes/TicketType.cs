using Evently.Common.Domain;
using Evently.Common.Domain.Design;
using Evently.Common.Domain.Money;
using Evently.Modules.Events.Domain.Events;

#pragma warning disable CA1054 // Background image URLs are stored as validated strings by design (EF-mapped value, validated as absolute http(s) at the application boundary).

namespace Evently.Modules.Events.Domain.TicketTypes;

public sealed class TicketType :Entity
{
    private TicketType() { }
    
    public Guid Id { get; private init; }
    public Guid EventId { get; private set; }
    public string Name { get; private set; }
    public decimal Price { get; private set; }
    public string Currency { get; private set; }
    public decimal Quantity { get; private set; }

    /// <summary>
    /// Optional ticket face color (hex, e.g. #7C3AED). Falls back to the event
    /// accent color, then to the brand color, when not set.
    /// </summary>
    public string? Color { get; private set; }

    /// <summary>
    /// Optional ticket face background image. Falls back to a gradient when not set.
    /// </summary>
    public string? BackgroundImageUrl { get; private set; }

    /// <summary>What this tier is: e.g. "Standing, front pit. Doors 19:00".</summary>
    public string? Description { get; private set; }

    /// <summary>Where the holder goes: a standing zone or seating section shown on the venue map.</summary>
    public string? Zone { get; private set; }

    /// <summary>Original price shown struck through while the tier is discounted.</summary>
    public decimal? CompareAtPrice { get; private set; }

    /// <summary>Most tickets of this tier one order may hold (anti-scalping).</summary>
    public int MaxPerOrder { get; private set; } = 10;

    private readonly List<TicketPerk> _perks = [];

    public IReadOnlyCollection<TicketPerk> Perks => [.. _perks];

    public const int MaxPerks = 12;
    
    /// <summary>A new tier, priced in the currency of its event.</summary>
    public static Result<TicketType> Create(
        Event @event,
        string name,
        decimal price,
        decimal quantity)
    {
        Result validPrice = TicketPrice.Check(price, @event.Currency);
        if (validPrice.IsFailure)
        {
            return Result.Failure<TicketType>(validPrice.Error);
        }

        var ticketType = new TicketType
        {
            Id = Guid.CreateVersion7(),
            EventId = @event.Id,
            Name = name,
            Price = price,
            Currency = @event.Currency,
            Quantity = quantity
        };
        
        ticketType.RaiseDomainEvent(new TicketTypeCreatedDomainEvent(ticketType.Id));

        return ticketType;
    }

    public Result UpdatePrice(decimal price)
    {
        if (Price == price)
        {
            return Result.Success();
        }

        Result validPrice = TicketPrice.Check(price, Currency);
        if (validPrice.IsFailure)
        {
            return validPrice;
        }

        Price = price;
        
        RaiseDomainEvent(new TicketTypePriceChangedDomainEvent(Id, price));

        return Result.Success();
    }

    /// <summary>
    /// Customizes the ticket face design. Display-only: no domain events are
    /// raised and nothing fans out to other modules.
    /// </summary>
    public Result UpdateDesign(string? color, string? backgroundImageUrl)
    {
        if (!string.IsNullOrWhiteSpace(color))
        {
            if (!TicketTypeDesign.IsValidHexColor(color.Trim()))
            {
                return Result.Failure(TicketTypeErrors.InvalidColor);
            }

            Color = color.Trim().ToUpperInvariant();
        }
        else
        {
            Color = null;
        }

        if (!string.IsNullOrWhiteSpace(backgroundImageUrl))
        {
            Result<MediaSource> image = EventMedia.Parse(backgroundImageUrl, EventMediaKind.Image);
            if (image.IsFailure)
            {
                return Result.Failure(TicketTypeErrors.InvalidBackgroundImageUrl);
            }

            BackgroundImageUrl = image.Value.Url;
        }
        else
        {
            BackgroundImageUrl = null;
        }

        return Result.Success();
    }

    /// <summary>The selling copy of the tier: description, zone, perks &amp; gifts, compare-at price, limit.</summary>
    public Result UpdateDetails(
        string? description,
        string? zone,
        decimal? compareAtPrice,
        int maxPerOrder,
        IReadOnlyCollection<TicketPerk> perks)
    {
        string? normalizedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        string? normalizedZone = string.IsNullOrWhiteSpace(zone) ? null : zone.Trim();

        if (normalizedDescription is { Length: > 500 } || normalizedZone is { Length: > 60 })
        {
            return Result.Failure(TicketTypeErrors.DetailsTooLong);
        }

        if (compareAtPrice is not null && compareAtPrice <= Price)
        {
            return Result.Failure(TicketTypeErrors.InvalidCompareAtPrice);
        }

        if (compareAtPrice is { } original && !Currencies.IsExact(original, Currency))
        {
            return TicketPrice.Check(original, Currency);
        }

        if (maxPerOrder is < 1 or > 50)
        {
            return Result.Failure(TicketTypeErrors.InvalidMaxPerOrder);
        }

        if (perks.Count > MaxPerks)
        {
            return Result.Failure(TicketTypeErrors.TooManyPerks(MaxPerks));
        }

        List<TicketPerk> normalizedPerks = [];
        foreach (TicketPerk perk in perks)
        {
            string title = perk.Title.Trim();
            string? detail = string.IsNullOrWhiteSpace(perk.Detail) ? null : perk.Detail.Trim();
            if (title.Length is 0 or > TicketPerk.MaxTitleLength || detail is { Length: > TicketPerk.MaxDetailLength })
            {
                return Result.Failure(TicketTypeErrors.InvalidPerk);
            }

            string? imageUrl = null;
            if (!string.IsNullOrWhiteSpace(perk.ImageUrl))
            {
                Result<MediaSource> image = EventMedia.Parse(perk.ImageUrl, EventMediaKind.Image);
                if (image.IsFailure)
                {
                    return image;
                }

                imageUrl = image.Value.Url;
            }

            normalizedPerks.Add(new TicketPerk(perk.Kind, title, detail, imageUrl));
        }

        Description = normalizedDescription;
        Zone = normalizedZone;
        CompareAtPrice = compareAtPrice;
        if (MaxPerOrder != maxPerOrder)
        {
            RaiseDomainEvent(new TicketTypeOrderLimitChangedDomainEvent(Id, maxPerOrder));
        }

        MaxPerOrder = maxPerOrder;
        _perks.Clear();
        _perks.AddRange(normalizedPerks);

        return Result.Success();
    }
}
