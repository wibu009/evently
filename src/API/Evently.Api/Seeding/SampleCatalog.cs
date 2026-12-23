#pragma warning disable CA1054, CA1056 // Sample media URLs are plain strings; the domain parses them (EventMedia.Parse).
using Evently.Common.Domain.Design;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Events.UpdateEventContentBlocks;
using Evently.Modules.Events.Domain.TicketTypes;

namespace Evently.Api.Seeding;

/// <summary>
/// The development catalog: three organizations (verified, unverified, suspended) and 21 events, each with its own
/// page design, cover, gallery (photos, YouTube embeds, looping clips), map pin and ticket tiers with perks.
///
/// Media sources, all free to embed:
///   * photos — Unsplash (Unsplash License, hot-linking is the documented way to use them);
///   * clips  — Pexels videos (Pexels License);
///   * videos — YouTube embeds of official channel uploads.
/// </summary>
internal static class SampleCatalog
{
    internal sealed record Look(
        EventPageLayout Layout,
        EventTypeface Typeface,
        EventTexture Texture,
        string Accent,
        string? Background,
        string? Foreground,
        string Tagline,
        EventSurfaceStyle SurfaceStyle = EventSurfaceStyle.Poster,
        EventCornerStyle CornerStyle = EventCornerStyle.Rounded,
        EventOrnamentStyle OrnamentStyle = EventOrnamentStyle.None,
        EventHeadlineStyle HeadlineStyle = EventHeadlineStyle.Uppercase,
        string? DarkAccent = null,
        string? DarkBackground = null,
        string? DarkForeground = null);

    internal sealed record OrganizationLook(
        Look Page,
        OrganizationEventListStyle EventListStyle = OrganizationEventListStyle.Grid,
        string? HeroBannerUrl = null,
        string? LogoUrl = null,
        string? WebsiteUrl = null,
        string? Location = null);

    internal sealed record Venue(string Name, double Latitude, double Longitude);

    internal sealed record Perk(TicketPerkKind Kind, string Title, string? Detail = null, string? ImageUrl = null);

    internal sealed record Tier(
        string Name,
        decimal Price,
        decimal Quantity,
        string? Description = null,
        string? Zone = null,
        decimal? CompareAtPrice = null,
        int MaxPerOrder = 10,
        string? Color = null,
        Perk[]? Perks = null);

    /// <summary>The first photo becomes the cover; a Cinematic page plays its first clip as the hero.</summary>
    internal sealed record Event(
        string Category,
        string Title,
        string Description,
        string Location,
        int StartsInDays,
        int StartHourUtc,
        int DurationHours,
        Look Look,
        Venue Venue,
        string[] Media,
        Tier[] Tiers,
        EventContentBlockInput[]? Sections = null);

    /// <summary>Fictional seller of record (example.* domains, made-up tax numbers).</summary>
    internal sealed record Seller(
        SellerEntityType EntityType,
        string LegalName,
        string CountryCode,
        string? TaxId,
        string Address,
        string BillingEmail,
        bool VatRegistered);

    internal sealed record Organization(
        string OwnerEmail,
        string Name,
        string Slug,
        string Description,
        OrganizationSetup Setup,
        Seller Seller,
        Event[] Events,
        OrganizationLook? Look = null,
        bool HasDemoManager = false);

    internal enum OrganizationSetup
    {
        Verified,
        Unverified,
        Suspended
    }

    internal static string Photo(string id, int width = 1600) =>
        $"https://images.unsplash.com/{id}?auto=format&fit=crop&w={width}&q=80";

    private static string Thumb(string id) => Photo(id, 640);

    private static string YouTube(string id) => $"https://www.youtube.com/watch?v={id}";

    // Pexels clips (720p, landscape) for Cinematic heroes.
    private const string ConcertClip = "https://videos.pexels.com/video-files/34059087/14445478_1280_720_30fps.mp4";
    private const string NeonClip = "https://videos.pexels.com/video-files/6800490/6800490-hd_1280_720_25fps.mp4";
    private const string RunClip = "https://videos.pexels.com/video-files/2102479/2102479-hd_1280_720_60fps.mp4";
    private const string FoodClip = "https://videos.pexels.com/video-files/11553208/11553208-hd_1280_720_25fps.mp4";

    // Shared perk illustrations.
    private static readonly string Tote = Thumb("photo-1574365569389-a10d488ca3fb");
    private static readonly string Poster = Thumb("photo-1596221780522-71f822d9f63b");
    private static readonly string Shirt = Thumb("photo-1521572163474-6864f9cf17ab");
    private static readonly string Medal = Thumb("photo-1741290106145-aa337fee53a4");
    private static readonly string Vinyl = Thumb("photo-1616714109948-c74fe5029a4d");
    private static readonly string Glass = Thumb("photo-1615332579037-3c44b3660b53");
    private static readonly string Cocktail = Thumb("photo-1566417713940-fe7c737a9ef2");

    private const string Ink = "#0B0B0C";
    private const string Paper = "#F4EFE6";

    internal static readonly string[] Categories =
    [
        "Music Festivals",
        "Tech & Innovation",
        "Food & Drink",
        "Arts & Theatre",
        "Sports & Fitness",
        "Workshops & Learning"
    ];

    internal static readonly Organization[] Organizations =
    [
        new Organization(
            "organizer@evently.local",
            "Evently Demo Promotions",
            "evently-demo",
            "Independent promoter running festivals, food fairs and small-format workshops across Germany since 2019.",
            OrganizationSetup.Verified,
            new Seller(SellerEntityType.Business, "Evently Demo Promotions GmbH", "DE", "DE000000001",
                "Torstraße 1, 10119 Berlin, Germany", "billing@demo-promotions.example", VatRegistered: true),
            [
                new Event(
                    "Music Festivals",
                    "Summer Sound Festival 2026",
                    "Three days of electronic music across four open-air stages on the old airfield, with headline DJs, live acts and sunrise sets.\n\nThe field opens at noon; the last set ends when the sun comes up. Water refills are free and the site is step-free throughout.",
                    "Tempelhofer Feld, Berlin",
                    30, 12, 59,
                    new Look(EventPageLayout.Cinematic, EventTypeface.Condensed, EventTexture.Grain, "#D7FF3A", Ink, Paper,
                        "Four stages. Three sunrises. One field."),
                    new Venue("Tempelhofer Feld", 52.4730, 13.4019),
                    [
                        Photo("photo-1582711012124-a56cf82307a0"),
                        ConcertClip,
                        YouTube("ryIz5jiT6Pc"),
                        Photo("photo-1619229725920-ac8b63b0631a"),
                        Photo("photo-1470229722913-7c0e2dbbafd3"),
                        Photo("photo-1506157786151-b8491531f063")
                    ],
                    [
                        new Tier("General Admission", 89m, 500, "All four stages, all three days.", "Field", 109m, 6, null,
                        [
                            new Perk(TicketPerkKind.Perk, "Re-entry wristband", "Leave and come back as often as you like."),
                            new Perk(TicketPerkKind.Gift, "Festival tote", "Screen-printed on organic cotton.", Tote)
                        ]),
                        new Tier("VIP Terrace", 199m, 120, "The raised terrace over the main stage, with its own bars.", "Terrace", null, 4, "#D7FF3A",
                        [
                            new Perk(TicketPerkKind.Perk, "Fast-lane entry"),
                            new Perk(TicketPerkKind.Perk, "Terrace bars and toilets", "No queues, real glasses."),
                            new Perk(TicketPerkKind.Gift, "Limited poster", "Numbered risograph print, 120 copies.", Poster)
                        ])
                    ]),
                new Event(
                    "Music Festivals",
                    "Winter Beats Weekender",
                    "An intimate indoor weekender with the finest house and disco across two heated halls by the harbour.\n\nFriday is all-vinyl; Saturday runs from 22:00 to late Sunday afternoon.",
                    "Harbour Hall, Hamburg",
                    5, 21, 34,
                    new Look(EventPageLayout.Split, EventTypeface.Grotesk, EventTexture.Halftone, "#FF3D7F", "#140A1F", "#F7E9FF",
                        "Two heated halls of house and disco."),
                    new Venue("Harbour Hall", 53.5450, 9.9680),
                    [
                        Photo("photo-1470225620780-dba8ba36b745"),
                        YouTube("c0-hvjV2A5Y"),
                        Photo("photo-1541126274323-dbac58d14741"),
                        Photo("photo-1571266028243-d220c6a7edbf")
                    ],
                    [
                        new Tier("Early Bird", 59m, 200, "Same weekend, earlier price. Limited to four per order.", null, 79m, 4),
                        new Tier("Standard", 79m, 300, null, null, null, 10, null,
                        [
                            new Perk(TicketPerkKind.Perk, "Coat check included"),
                            new Perk(TicketPerkKind.Gift, "Welcome drink", null, Cocktail)
                        ])
                    ]),
                new Event(
                    "Music Festivals",
                    "Riverside Jazz Nights",
                    "Smooth jazz quartets and big-band evenings on the riverfront stage under open skies.\n\nTwo sets a night with a short interval; the bar stays open until the last encore.",
                    "Övelgönne, Hamburg",
                    45, 18, 5,
                    new Look(EventPageLayout.Editorial, EventTypeface.Imperial, EventTexture.ArtDeco, "#9B6D1F", "#FAF6EE", "#1D1912",
                        "Brass, bass and the river at dusk.",
                        EventSurfaceStyle.Classic, EventCornerStyle.Sharp, EventOrnamentStyle.Filigree, EventHeadlineStyle.TitleCase,
                        "#E2BA6B", "#0E1525", "#F5ECDA"),
                    new Venue("Övelgönne beach stage", 53.5446, 9.9178),
                    [
                        Photo("photo-1415201364774-f6f0bb35f28f"),
                        YouTube("PesGwOhsruc"),
                        Photo("photo-1511192336575-5a79af67a629"),
                        Photo("photo-1507676184212-d03ab07a01bf")
                    ],
                    [
                        new Tier("Lawn", 45m, 250, "Bring a blanket; chairs are available to rent.", "Lawn"),
                        new Tier("Front Row", 95m, 60, "Seated in front of the stage with table service.", "Rows A–C", null, 2, "#C8A15A",
                        [
                            new Perk(TicketPerkKind.Perk, "Reserved table for two"),
                            new Perk(TicketPerkKind.Gift, "Signed set list", "From the night's headliner.", Poster)
                        ])
                    ]),
                new Event(
                    "Tech & Innovation",
                    "Future Tech Summit 2026",
                    "Two stages of keynotes, live demos and founder panels on AI, robotics and green tech.\n\nAll talks are recorded; pass holders get the recordings a week after the event.",
                    "Messe Berlin, Berlin",
                    60, 8, 9,
                    new Look(EventPageLayout.Split, EventTypeface.Mono, EventTexture.Grid, "#3AA8FF", null, null,
                        "Keynotes, live demos and founders on the record."),
                    new Venue("Messe Berlin, Hall 7", 52.5030, 13.2720),
                    [
                        Photo("photo-1592758080692-b6a5dbe9c725"),
                        YouTube("AArI948SDz8"),
                        Photo("photo-1540575467063-178a50c2df87"),
                        Photo("photo-1587825140708-dfaf72ae4b04")
                    ],
                    [
                        new Tier("Standard Pass", 249m, 800, "Both stages, the expo floor and lunch.", null, 299m, 10, null,
                        [
                            new Perk(TicketPerkKind.Perk, "All keynote stages"),
                            new Perk(TicketPerkKind.Gift, "Summit hoodie", null, Shirt)
                        ]),
                        new Tier("Executive Pass", 599m, 150, "Front-block seating and the speakers' lounge.", "Front block", null, 2, "#3AA8FF",
                        [
                            new Perk(TicketPerkKind.Perk, "Speakers' lounge"),
                            new Perk(TicketPerkKind.Perk, "Dinner with the speakers", "Seated dinner on the first evening."),
                            new Perk(TicketPerkKind.Gift, "Hardware dev kit", "A robotics starter kit to take home.")
                        ])
                    ]),
                new Event(
                    "Tech & Innovation",
                    "AI Builders Hackathon",
                    "Thirty hours of building with foundation models. Teams, mentors, GPUs and far too much coffee.\n\nSolo? We match teams on Friday evening. Demos and prizes on Sunday afternoon.",
                    "Factory Görlitzer Park, Berlin",
                    21, 16, 30,
                    new Look(EventPageLayout.Poster, EventTypeface.Mono, EventTexture.Grid, "#9B6CFF", Ink, "#E8FFE0",
                        "Thirty hours. Real GPUs. Ship something."),
                    new Venue("Factory Görlitzer Park", 52.4975, 13.4380),
                    [
                        Photo("photo-1504384308090-c894fdcc538d"),
                        Photo("photo-1563461660947-507ef49e9c47"),
                        Photo("photo-1762512346988-045f4d5ad2b3")
                    ],
                    [
                        new Tier("Hacker", 29m, 300, "Food, drinks and a desk for the whole weekend.", null, null, 1, null,
                        [
                            new Perk(TicketPerkKind.Perk, "GPU credits", "A100 hours for the weekend."),
                            new Perk(TicketPerkKind.Gift, "Hackathon tee", null, Shirt)
                        ]),
                        new Tier("Student", 15m, 100, "Valid student ID required at the door.", null, null, 1)
                    ]),
                new Event(
                    "Tech & Innovation",
                    "Cloud Native Days Munich",
                    "A practitioner conference on Kubernetes, platform engineering and observability. No vendor pitches on the main stage.",
                    "MOC, Munich",
                    75, 8, 8,
                    new Look(EventPageLayout.Editorial, EventTypeface.Grotesk, EventTexture.None, "#2E7DFF", null, null,
                        "Platform engineering, from people who run it."),
                    new Venue("MOC Event Center", 48.1855, 11.5912),
                    [
                        Photo("photo-1540575467063-178a50c2df87"),
                        Photo("photo-1529070538774-1843cb3265df"),
                        Photo("photo-1594122230689-45899d9e6f69")
                    ],
                    [
                        new Tier("Early Bird", 149m, 400, null, null, 199m),
                        new Tier("Standard", 199m, 400)
                    ]),
                new Event(
                    "Food & Drink",
                    "Street Food Carnival",
                    "Forty stalls from twelve countries, craft sodas and a late-night dessert alley.\n\nVegan and gluten-free stalls are marked on the map at the entrance.",
                    "Markthalle Neun, Berlin",
                    3, 11, 7,
                    new Look(EventPageLayout.Cinematic, EventTypeface.Condensed, EventTexture.Halftone, "#FF5A1F", "#FFF4E0", "#1A0E05",
                        "Forty stalls, twelve countries, one dessert alley."),
                    new Venue("Markthalle Neun", 52.5020, 13.4320),
                    [
                        Photo("photo-1552912470-ee2e96439539"),
                        FoodClip,
                        YouTube("vHsuChTwBsw"),
                        Photo("photo-1628532429788-c35922b5e6c1"),
                        Photo("photo-1612687286248-9811801bd618")
                    ],
                    [
                        new Tier("Taster Pass", 19m, 600, "Entry and five tasting tokens.", null, null, 10, null,
                        [
                            new Perk(TicketPerkKind.Gift, "Five tasting tokens")
                        ]),
                        new Tier("Foodie Pass", 39m, 200, "Entry, ten tokens and the fast lane at three stalls.", null, 49m, 6, "#FF5A1F",
                        [
                            new Perk(TicketPerkKind.Gift, "Ten tasting tokens"),
                            new Perk(TicketPerkKind.Perk, "Skip the line at three stalls")
                        ])
                    ]),
                new Event(
                    "Food & Drink",
                    "Craft Beer & Vinyl Fair",
                    "Independent breweries pour limited batches while DJs spin all-vinyl sets. Record dealers fill the ground floor.",
                    "Uebel & Gefährlich, Hamburg",
                    50, 16, 6,
                    new Look(EventPageLayout.Poster, EventTypeface.Serif, EventTexture.Grain, "#F2B705", "#1B120A", "#F6E7C8",
                        "Small batches, big records."),
                    new Venue("Uebel & Gefährlich (Feldstraße bunker)", 53.5560, 9.9680),
                    [
                        Photo("photo-1584225065152-4a1454aa3d4e"),
                        Photo("photo-1602848597941-0d3d3a2c1241"),
                        Photo("photo-1623937228271-992646fb0fba")
                    ],
                    [
                        new Tier("Entry", 25m, 350, null, null, null, 10, null,
                        [
                            new Perk(TicketPerkKind.Gift, "Tasting glass", "Yours to keep.", Glass)
                        ]),
                        new Tier("Connoisseur", 55m, 80, "Limited-batch pours and a record voucher.", null, null, 2, "#F2B705",
                        [
                            new Perk(TicketPerkKind.Perk, "Limited-batch pours"),
                            new Perk(TicketPerkKind.Gift, "Record store voucher", "Worth 15 at any dealer on the floor.", Vinyl)
                        ])
                    ]),
                new Event(
                    "Food & Drink",
                    "Wine Harvest Evening",
                    "A guided tasting through the new vintage in the baroque cellar, followed by a winemaker dinner in the orangery.",
                    "Schloss Vollrads, Rheingau",
                    100, 17, 4,
                    new Look(EventPageLayout.Classical, EventTypeface.Imperial, EventTexture.ArtDeco, "#9B2335", "#FAF4EA", "#1D1412",
                        "The new vintage, poured in a baroque cellar.",
                        EventSurfaceStyle.Classic, EventCornerStyle.Arch, EventOrnamentStyle.Filigree, EventHeadlineStyle.Italic,
                        "#E893A0", "#1E0A10", "#F7E7CE"),
                    new Venue("Schloss Vollrads", 50.0128, 8.0225),
                    [
                        Photo("photo-1611575189074-9dfbbceb258a"),
                        YouTube("AC5TuKscn08"),
                        Photo("photo-1561906814-23da9a8bfee0"),
                        Photo("photo-1562663729-4971d6802f4a")
                    ],
                    [
                        new Tier("Classic", 65m, 180, "Six wines with the cellar master."),
                        new Tier("Grand Cru", 120m, 50, "The tasting plus the winemaker dinner.", null, null, 2, "#8C1C3A",
                        [
                            new Perk(TicketPerkKind.Perk, "Winemaker dinner", "Four courses in the orangery."),
                            new Perk(TicketPerkKind.Gift, "A bottle of the new vintage")
                        ])
                    ]),
                new Event(
                    "Arts & Theatre",
                    "Neon Dreams Immersive",
                    "A walk-through light installation across a decommissioned power station. Headphones on, phones away.\n\nThe route takes about an hour; timed entry every fifteen minutes.",
                    "Kraftwerk, Berlin",
                    40, 18, 3,
                    new Look(EventPageLayout.Stage, EventTypeface.AvantGarde, EventTexture.Scanlines, "#007D8C", "#EDF8FA", "#081C21",
                        "Headphones on. Lights everywhere.",
                        EventSurfaceStyle.Glass, EventCornerStyle.Soft, EventOrnamentStyle.Geometric, EventHeadlineStyle.Uppercase,
                        "#00F0FF", "#07070F", "#E9F7FF"),
                    new Venue("Kraftwerk Berlin", 52.5105, 13.4199),
                    [
                        Photo("photo-1561794919-75618574e915"),
                        NeonClip,
                        YouTube("IOO2E46ez0s"),
                        Photo("photo-1589431882969-f74b941beb0e"),
                        Photo("photo-1594047752131-1ec0a6dfa4fc")
                    ],
                    [
                        new Tier("Standard", 35m, 500, "Timed entry; arrive within your slot."),
                        new Tier("After Dark", 55m, 150, "Late slot with a live modular set.", "After 22:00", null, 4, "#00F0FF")
                    ]),
                new Event(
                    "Arts & Theatre",
                    "Shakespeare in the Park",
                    "A Midsummer Night's Dream performed on the open-air stage by the lake. Blankets encouraged, picnics welcome.",
                    "Englischer Garten, Munich",
                    70, 19, 3,
                    new Look(EventPageLayout.Classical, EventTypeface.Serif, EventTexture.Paper, "#2F6B3A", "#F7F3E9", "#192118",
                        "Bring a blanket. Bring a friend.",
                        EventSurfaceStyle.Classic, EventCornerStyle.Arch, EventOrnamentStyle.Botanical, EventHeadlineStyle.Italic,
                        "#78C284", "#0E1911", "#EDF4EC"),
                    new Venue("Englischer Garten, lake stage", 48.1642, 11.6056),
                    [
                        Photo("photo-1758818035036-5c6a3faf9996"),
                        YouTube("9HbXy3XrriQ"),
                        Photo("photo-1785444330224-71299a450f3d")
                    ],
                    [
                        new Tier("Lawn", 22m, 400, null, "Lawn (bring a blanket)"),
                        new Tier("Reserved", 38m, 120, "Chairs in the first eight rows.", "Rows 1–8", null, 6, null,
                        [
                            new Perk(TicketPerkKind.Gift, "Programme booklet")
                        ])
                    ]),
                new Event(
                    "Arts & Theatre",
                    "Modern Visions Expo",
                    "Photography, sculpture and digital art from forty emerging European artists, with curator tours every hour.",
                    "Deichtorhallen, Hamburg",
                    9, 10, 8,
                    new Look(EventPageLayout.Gallery, EventTypeface.Editorial, EventTexture.Paper, "#C83E2B", "#F6F5F1", "#161616",
                        "Forty artists you'll hear about next year.",
                        EventSurfaceStyle.Gallery, EventCornerStyle.Sharp, EventOrnamentStyle.None, EventHeadlineStyle.TitleCase,
                        "#FF6B57", "#111214", "#F2F0EB"),
                    new Venue("Deichtorhallen", 53.5476, 10.0051),
                    [
                        Photo("photo-1569783721854-33a99b4c0bae"),
                        Photo("photo-1582555172866-f73bb12a2ab3"),
                        Photo("photo-1578855019520-af8101c056e2")
                    ],
                    [
                        new Tier("Day Pass", 18m, 700),
                        new Tier("Weekend", 28m, 300, "Both days, with one curator tour.", null, 36m)
                    ]),
                new Event(
                    "Sports & Fitness",
                    "City Night Run 10K",
                    "A floodlit 10K through the park with live drummers at every kilometre marker. Chip-timed, all paces welcome.",
                    "Olympiapark, Munich",
                    35, 20, 4,
                    new Look(EventPageLayout.Cinematic, EventTypeface.Condensed, EventTexture.None, "#D7FF3A", Ink, Paper,
                        "10K under floodlights, drummers at every marker."),
                    new Venue("Olympiapark", 48.1730, 11.5466),
                    [
                        Photo("photo-1552674605-db6ffd4facb5"),
                        RunClip,
                        YouTube("GhJflSt0zSc"),
                        Photo("photo-1534085838602-9624ac7ab9e5")
                    ],
                    [
                        new Tier("Runner", 30m, 1000, "Chip timing and the finisher medal.", null, null, 4, null,
                        [
                            new Perk(TicketPerkKind.Perk, "Chip timing"),
                            new Perk(TicketPerkKind.Gift, "Finisher medal", null, Medal)
                        ]),
                        new Tier("Runner + Shirt", 45m, 400, "Everything in Runner, plus the technical shirt.", null, null, 4, "#D7FF3A",
                        [
                            new Perk(TicketPerkKind.Gift, "Finisher medal", null, Medal),
                            new Perk(TicketPerkKind.Gift, "Technical shirt", "Pick your size at bib collection.", Shirt)
                        ])
                    ]),
                new Event(
                    "Sports & Fitness",
                    "Urban Climbing Open",
                    "Bouldering qualifiers by day, finals and afterparty by night. All levels welcome; categories by grade.",
                    "Boulderwelt, Cologne",
                    25, 9, 12,
                    new Look(EventPageLayout.Poster, EventTypeface.Condensed, EventTexture.Halftone, "#FF7A00", null, null,
                        "Qualifiers by day. Finals under the lights."),
                    new Venue("Boulderwelt Cologne", 50.9496, 6.9170),
                    [
                        Photo("photo-1564769662533-4f00a87b4056"),
                        YouTube("Zx4aOAxGrqU"),
                        Photo("photo-1696105538782-7815474f28e0")
                    ],
                    [
                        new Tier("Competitor", 40m, 150, "Qualifiers 10:00–16:00. Chalk provided.", null, null, 1),
                        new Tier("Spectator", 12m, 300, "Finals and the afterparty.", "Gallery")
                    ]),
                new Event(
                    "Sports & Fitness",
                    "Spree Rowing Regatta",
                    "Sprint races on the river followed by a riverside picnic and the awards ceremony.",
                    "Treptower Park, Berlin",
                    80, 9, 6,
                    new Look(EventPageLayout.Editorial, EventTypeface.Serif, EventTexture.None, "#1F5FAD", "#EAF2FF", "#0B1B2B",
                        "Eight lanes, one river, one picnic."),
                    new Venue("Treptower Park", 52.4884, 13.4706),
                    [
                        Photo("photo-1569406125624-98ee19b01d4a"),
                        Photo("photo-1601670463842-210f77e864e0"),
                        Photo("photo-1526663089957-f2aa2776f572")
                    ],
                    [
                        new Tier("Crew Seat", 50m, 96, "One seat in a crew of eight.", "Boat house", null, 8),
                        new Tier("Riverside Picnic", 20m, 250, null, null, null, 10, null,
                        [
                            new Perk(TicketPerkKind.Gift, "Picnic basket", "Local bread, cheese and lemonade.")
                        ])
                    ]),
                new Event(
                    "Workshops & Learning",
                    "Sourdough Masterclass",
                    "Mix, fold and bake your first loaf in a working bakery, with starter culture to take home.\n\nAprons provided. Wear closed shoes.",
                    "Backstube, Cologne",
                    12, 9, 4,
                    new Look(EventPageLayout.Split, EventTypeface.Serif, EventTexture.Grain, "#B5651D", "#FBF3E6", "#2B1A0E",
                        "Leave with a loaf and a living starter."),
                    new Venue("Backstube Köln", 50.9375, 6.9603),
                    [
                        Photo("photo-1613396874083-2d5fbe59ae79"),
                        YouTube("QWiouzzCUcs"),
                        Photo("photo-1590301157172-7ba48dd1c2b2"),
                        Photo("photo-1559811814-e2c57b5e69df")
                    ],
                    [
                        new Tier("Standard", 75m, 24, "One place at the bench.", null, null, 2, null,
                        [
                            new Perk(TicketPerkKind.Gift, "Starter culture jar", "Fed and ready to bake with.")
                        ]),
                        new Tier("Duo", 130m, 12, "Two places at one bench.", null, 150m, 1, "#B5651D")
                    ]),
                new Event(
                    "Workshops & Learning",
                    "Analog Photography Walk",
                    "A guided photo walk through Kreuzberg with loaner film cameras, ending with a tour of a working film lab.",
                    "Kreuzberg, Berlin",
                    18, 14, 5,
                    new Look(EventPageLayout.Poster, EventTypeface.Mono, EventTexture.Grain, "#E8B90F", "#111111", "#F2F2F2",
                        "Thirty-six frames. Make them count."),
                    new Venue("Kottbusser Tor (meeting point)", 52.4986, 13.4180),
                    [
                        Photo("photo-1563298258-c9b0371b55cc"),
                        Photo("photo-1491796014055-e6835cdcd4c6"),
                        Photo("photo-1595401735913-4ca17c66e755")
                    ],
                    [
                        new Tier("Standard", 49m, 20, null, null, null, 2, null,
                        [
                            new Perk(TicketPerkKind.Perk, "Loaner camera"),
                            new Perk(TicketPerkKind.Gift, "Roll of colour film")
                        ]),
                        new Tier("Darkroom Add-on", 89m, 10, "The walk plus an evening printing your own photos.", null, null, 1, "#E8B90F")
                    ]),
                new Event(
                    "Workshops & Learning",
                    "Pottery & Glaze Evening",
                    "Throw, trim and glaze two pieces in a candle-lit studio. Firing included; collect your pieces two weeks later.",
                    "Atelier, Hamburg",
                    28, 18, 3,
                    new Look(EventPageLayout.Editorial, EventTypeface.Serif, EventTexture.None, "#C26A4A", Paper, "#141414",
                        "Throw, trim, glaze. We fire it for you."),
                    new Venue("Atelier Schanze", 53.5636, 9.9636),
                    [
                        Photo("photo-1595351298020-038700609878"),
                        YouTube("OPVp_FDEkdA"),
                        Photo("photo-1590605095243-072811dbe64c"),
                        Photo("photo-1609881583302-61548332039c")
                    ],
                    [
                        new Tier("Standard", 58m, 16, "Two pieces, glazed and fired.", null, null, 2),
                        new Tier("Standard + Extra Piece", 74m, 16, "Three pieces, glazed and fired.", null, null, 2, "#C26A4A")
                    ])
            ],
            new OrganizationLook(
                new Look(EventPageLayout.Stage, EventTypeface.Imperial, EventTexture.ArtDeco, "#9B6D1F", "#FAF6EE", "#1B1712",
                    "Curated live nights, harbour stages and seasonal salons across Germany.",
                    EventSurfaceStyle.Classic, EventCornerStyle.Sharp, EventOrnamentStyle.Filigree, EventHeadlineStyle.TitleCase,
                    "#D7FF3A", "#111210", "#F4EFE6"),
                OrganizationEventListStyle.Editorial,
                Photo("photo-1470229722913-7c0e2dbbafd3"),
                Thumb("photo-1514525253161-7a46d19cd819"),
                "https://demo-promotions.example",
                "Berlin & Hamburg, Germany"),
            HasDemoManager: true),
        new Organization(
            "promoter@evently.local",
            "Nachtschicht Collective",
            "nachtschicht",
            "A DIY club night collective throwing warehouse parties in Berlin and Hamburg.",
            // Unverified organizers sell within the starter plan (about USD 2,000 of paid tickets per event): keep tiers small.
            OrganizationSetup.Unverified,
            new Seller(SellerEntityType.Individual, "Pia Promoter", "DE", null,
                "Warschauer Straße 70, 10243 Berlin, Germany", "pia@nachtschicht.example", VatRegistered: false),
            [
                new Event(
                    "Music Festivals",
                    "Warehouse 47: All Night Long",
                    "Six DJs, one room, no phones on the floor. Doors at 23:00, last track at 10:00.",
                    "Warehouse 47, Berlin",
                    9, 22, 11,
                    new Look(EventPageLayout.Brutalist, EventTypeface.Kinetic, EventTexture.Halftone, "#D92662", "#F4F2ED", "#111111",
                        "One room. Eleven hours. No phones.",
                        EventSurfaceStyle.Brutal, EventCornerStyle.Sharp, EventOrnamentStyle.Stamp, EventHeadlineStyle.Uppercase,
                        "#FF3D7F", "#0C0B0E", "#F7F2EB"),
                    new Venue("Warehouse 47", 52.4934, 13.4467),
                    [
                        Photo("photo-1594623930572-300a3011d9ae"),
                        Photo("photo-1630395822970-acd6a691d97e")
                    ],
                    [
                        new Tier("Early Entry", 18m, 40, "Before 01:00.", null, 25m, 4),
                        new Tier("Standard", 25m, 50)
                    ]),
                new Event(
                    "Music Festivals",
                    "Rooftop Sessions Vol. 3",
                    "Sunset to midnight on a car-park rooftop: three selectors, one view of the harbour cranes.",
                    "Parkhaus Rooftop, Hamburg",
                    16, 17, 7,
                    new Look(EventPageLayout.Poster, EventTypeface.Grotesk, EventTexture.Grain, "#FFB000", null, null,
                        "Sunset, selectors, cranes."),
                    new Venue("Parkhaus Rooftop", 53.5466, 9.9852),
                    [
                        Photo("photo-1619229666372-3c26c399a4cb"),
                        Photo("photo-1619229667009-e7e51684e8e6")
                    ],
                    [
                        new Tier("Standard", 22m, 90)
                    ])
            ],
            new OrganizationLook(
                new Look(EventPageLayout.Brutalist, EventTypeface.Kinetic, EventTexture.Halftone, "#D92662", "#F2F0EC", "#111111",
                    "Concrete rooms, no flash, resident selectors.",
                    EventSurfaceStyle.Brutal, EventCornerStyle.Sharp, EventOrnamentStyle.Stamp, EventHeadlineStyle.Uppercase,
                    "#FF3D7F", "#0B0A0D", "#F4F1EA"),
                OrganizationEventListStyle.Lineup,
                Photo("photo-1594623930572-300a3011d9ae"),
                null,
                null,
                "Berlin, Germany")),
        new Organization(
            "promoter@evently.local",
            "Ghost Kitchen Pop-ups",
            "ghost-kitchen",
            "Secret supper clubs in borrowed restaurants.",
            OrganizationSetup.Suspended,
            new Seller(SellerEntityType.Business, "Ghost Kitchen Co., Ltd. (sample)", "VN", "0000000002",
                "21 Nguyen Hue St, District 1, Ho Chi Minh City, Vietnam", "billing@ghost-kitchen.example", VatRegistered: true),
            [
                new Event(
                    "Food & Drink",
                    "Secret Supper Club",
                    "Seven courses in a restaurant we reveal the day before. Dietary needs handled on request.",
                    "Location revealed by email, Berlin",
                    20, 19, 4,
                    new Look(EventPageLayout.Editorial, EventTypeface.Serif, EventTexture.Grain, "#C9A227", "#101010", "#F4EFE6",
                        "Seven courses. One secret address."),
                    new Venue("Berlin Mitte", 52.5200, 13.4050),
                    [
                        Photo("photo-1572116469696-31de0f17cc34"),
                        Photo("photo-1597241693839-07d7fb803af1")
                    ],
                    [
                        new Tier("Seat", 1_950_000m, 23, "Wine pairing available on the night.", null, null, 2)
                    ])
            ],
            new OrganizationLook(
                new Look(EventPageLayout.Classical, EventTypeface.Serif, EventTexture.Paper, "#8C6D1F", "#FBF7EE", "#1E1912",
                    "Seven courses in borrowed rooms.",
                    EventSurfaceStyle.Classic, EventCornerStyle.Arch, EventOrnamentStyle.Botanical, EventHeadlineStyle.Italic,
                    "#E0BD63", "#12100C", "#F6EFE2"),
                OrganizationEventListStyle.Grid,
                null,
                null,
                null,
                "Berlin Mitte"))
    ];
}
