#pragma warning disable CA1054, CA1056 // The illustration URL is stored as a validated string (parsed by EventMedia).

namespace Evently.Modules.Events.Domain.TicketTypes;

public enum TicketPerkKind
{
    /// <summary>An experience or access right (fast lane, meet &amp; greet, lounge).</summary>
    Perk = 0,

    /// <summary>A physical or digital item handed to the holder (tote bag, poster, NFT drop).</summary>
    Gift = 1
}

/// <summary>One line of what a ticket tier includes, optionally illustrated.</summary>
public sealed class TicketPerk
{
    public const int MaxTitleLength = 80;
    public const int MaxDetailLength = 280;

    private TicketPerk()
    {
    }

    public TicketPerk(TicketPerkKind kind, string title, string? detail, string? imageUrl)
    {
        Kind = kind;
        Title = title;
        Detail = detail;
        ImageUrl = imageUrl;
    }

    public TicketPerkKind Kind { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? Detail { get; private set; }

    public string? ImageUrl { get; private set; }
}
