using Evently.Common.Domain.Design;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Events.UpdateEventContentBlocks;
using Evently.Modules.Events.Domain.Events;
using static Evently.Api.Seeding.SampleCatalog;
using BlockStyle = Evently.Modules.Events.Domain.Events.EventBlockStyle;
using Corner = Evently.Common.Domain.Design.EventCornerStyle;
using Event = Evently.Api.Seeding.SampleCatalog.Event;
using Font = Evently.Common.Domain.Design.EventTypeface;
using Headline = Evently.Common.Domain.Design.EventHeadlineStyle;
using Kind = Evently.Modules.Events.Domain.Events.EventBlockKind;
using Layout = Evently.Common.Domain.Design.EventPageLayout;
using Ornament = Evently.Common.Domain.Design.EventOrnamentStyle;
using Surface = Evently.Common.Domain.Design.EventSurfaceStyle;
using Texture = Evently.Common.Domain.Design.EventTexture;
using Tone = Evently.Modules.Events.Domain.Events.EventBlockTone;

namespace Evently.Api.Seeding;

/// <summary>
/// The design showcase of the development data: twelve organizations with three events each, and no two pages that share a
/// combination of layout, typeface, texture, surface, corners, ornament and headline. It is added next to the base catalog
/// (<see cref="SampleCatalog"/>), also to a database that already has data. All names are fictional; the photos are those of the
/// base catalog, and some pages have none on purpose.
/// </summary>
internal static class SampleShowcase
{
    private static readonly string Turntable = SampleCatalog.Photo("photo-1470225620780-dba8ba36b745");
    private static readonly string BlueMixer = SampleCatalog.Photo("photo-1541126274323-dbac58d14741");
    private static readonly string DjLaptop = SampleCatalog.Photo("photo-1571266028243-d220c6a7edbf");
    private static readonly string Saxophone = SampleCatalog.Photo("photo-1415201364774-f6f0bb35f28f");
    private static readonly string Trumpet = SampleCatalog.Photo("photo-1511192336575-5a79af67a629");
    private static readonly string Microphone = SampleCatalog.Photo("photo-1507676184212-d03ab07a01bf");
    private static readonly string Screening = SampleCatalog.Photo("photo-1592758080692-b6a5dbe9c725");
    private static readonly string Audience = SampleCatalog.Photo("photo-1540575467063-178a50c2df87");
    private static readonly string TedStage = SampleCatalog.Photo("photo-1587825140708-dfaf72ae4b04");
    private static readonly string Office = SampleCatalog.Photo("photo-1504384308090-c894fdcc538d");
    private static readonly string NightWork = SampleCatalog.Photo("photo-1563461660947-507ef49e9c47");
    private static readonly string DeskFromAbove = SampleCatalog.Photo("photo-1762512346988-045f4d5ad2b3");
    private static readonly string Notebook = SampleCatalog.Photo("photo-1529070538774-1843cb3265df");
    private static readonly string LectureHall = SampleCatalog.Photo("photo-1594122230689-45899d9e6f69");
    private static readonly string StreetKitchen = SampleCatalog.Photo("photo-1552912470-ee2e96439539");
    private static readonly string MarketCooks = SampleCatalog.Photo("photo-1628532429788-c35922b5e6c1");
    private static readonly string MarketFromAbove = SampleCatalog.Photo("photo-1612687286248-9811801bd618");
    private static readonly string VinylRecord = SampleCatalog.Photo("photo-1602848597941-0d3d3a2c1241");
    private static readonly string WineShelf = SampleCatalog.Photo("photo-1611575189074-9dfbbceb258a");
    private static readonly string BarrelCellar = SampleCatalog.Photo("photo-1561906814-23da9a8bfee0");
    private static readonly string WineTunnel = SampleCatalog.Photo("photo-1562663729-4971d6802f4a");
    private static readonly string LightLines = SampleCatalog.Photo("photo-1561794919-75618574e915");
    private static readonly string NeonTunnel = SampleCatalog.Photo("photo-1589431882969-f74b941beb0e");
    private static readonly string NeonShards = SampleCatalog.Photo("photo-1594047752131-1ec0a6dfa4fc");
    private static readonly string OpenAirPlay = SampleCatalog.Photo("photo-1758818035036-5c6a3faf9996");
    private static readonly string GalleryVisitors = SampleCatalog.Photo("photo-1569783721854-33a99b4c0bae");
    private static readonly string GalleryBench = SampleCatalog.Photo("photo-1582555172866-f73bb12a2ab3");
    private static readonly string OrangeMural = SampleCatalog.Photo("photo-1578855019520-af8101c056e2");
    private static readonly string Runners = SampleCatalog.Photo("photo-1552674605-db6ffd4facb5");
    private static readonly string CityFromAbove = SampleCatalog.Photo("photo-1534085838602-9624ac7ab9e5");
    private static readonly string Climber = SampleCatalog.Photo("photo-1564769662533-4f00a87b4056");
    private static readonly string ClimberWall = SampleCatalog.Photo("photo-1696105538782-7815474f28e0");
    private static readonly string RowersDusk = SampleCatalog.Photo("photo-1569406125624-98ee19b01d4a");
    private static readonly string RowersFromAbove = SampleCatalog.Photo("photo-1601670463842-210f77e864e0");
    private static readonly string RowersWaves = SampleCatalog.Photo("photo-1526663089957-f2aa2776f572");
    private static readonly string BreadHands = SampleCatalog.Photo("photo-1613396874083-2d5fbe59ae79");
    private static readonly string BreadLoaf = SampleCatalog.Photo("photo-1590301157172-7ba48dd1c2b2");
    private static readonly string BreadSlices = SampleCatalog.Photo("photo-1559811814-e2c57b5e69df");
    private static readonly string CameraPile = SampleCatalog.Photo("photo-1563298258-c9b0371b55cc");
    private static readonly string CameraBeach = SampleCatalog.Photo("photo-1491796014055-e6835cdcd4c6");
    private static readonly string CameraOrange = SampleCatalog.Photo("photo-1595401735913-4ca17c66e755");
    private static readonly string PotteryTools = SampleCatalog.Photo("photo-1595351298020-038700609878");
    private static readonly string PotteryJar = SampleCatalog.Photo("photo-1590605095243-072811dbe64c");
    private static readonly string PotteryWheel = SampleCatalog.Photo("photo-1609881583302-61548332039c");
    private static readonly string ConfettiShow = SampleCatalog.Photo("photo-1514525253161-7a46d19cd819");
    private static readonly string DjLights = SampleCatalog.Photo("photo-1594623930572-300a3011d9ae");
    private static readonly string BlueRave = SampleCatalog.Photo("photo-1630395822970-acd6a691d97e");
    private static readonly string CityStage = SampleCatalog.Photo("photo-1619229666372-3c26c399a4cb");
    private static readonly string WarmBar = SampleCatalog.Photo("photo-1572116469696-31de0f17cc34");
    private static readonly string CocktailDark = SampleCatalog.Photo("photo-1597241693839-07d7fb803af1");
    private static readonly string Vinyl = SampleCatalog.Photo("photo-1616714109948-c74fe5029a4d");
    private static readonly string CocktailPour = SampleCatalog.Photo("photo-1566417713940-fe7c737a9ef2");

    internal static readonly Organization[] Organizations =
    [
        Studio(
            "Lotus and Lacquer House",
            "lotus-lacquer",
            "A restored merchant house in the Old Quarter for chamber music, water puppetry and lacquer painting.",
            "Hanoi, Vietnam",
            "VN",
            new OrganizationLook(
                new Look(Layout.Classical, Font.Imperial, Texture.ArtDeco, "#9A2B1F", "#FBF4E6", "#21130D", "Old Quarter evenings in red lacquer and gold.",
                    Surface.Classic, Corner.Arch, Ornament.Filigree, Headline.TitleCase, "#E8B65A", "#1A0B09", "#F8EBD5"),
                OrganizationEventListStyle.Editorial,
                OpenAirPlay,
                Location: "Hanoi, Vietnam"),
            [
                new Event(
                    "Arts & Theatre",
                    "Water Puppets by Lantern Light",
                    "A one-hour programme of eleven classic scenes, performed on the courtyard pond with a live folk ensemble.",
                    "Old Quarter, Hanoi",
                    12, 12, 2,
                    new Look(Layout.Classical, Font.Imperial, Texture.ArtDeco, "#A8321F", "#FCF3E3", "#24120C", "Eleven scenes on dark water.",
                        Surface.Classic, Corner.Arch, Ornament.Filigree, Headline.TitleCase, "#F0BE62", "#1C0A08", "#FAEBD3"),
                    new Venue("Lotus and Lacquer House", 21.0340, 105.8500),
                    [OpenAirPlay, LightLines],
                    [
                        new Tier("Courtyard bench", 450_000m, 90),
                        new Tier("Front row cushion", 800_000m, 24)
                    ],
                    [
                        Section(Kind.About),
                        Section(Kind.Schedule, BlockStyle.List, Tone.Tinted, items:
                        [
                            Item("Doors and tea", null, "18:30"),
                            Item("First scene: the dragon dance", null, "19:00"),
                            Item("Meet the puppeteers", null, "20:00")
                        ]),
                        Section(Kind.EntryRules, BlockStyle.Cards, items:
                        [
                            Item("Front row gets splashed", null, null, "Aprons are handed out at the door."),
                            Item("No flash photography")
                        ]),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Arts & Theatre",
                    "The Gilded Winter Opera Gala",
                    "Arias and duets from three centuries, sung in black tie under the restored ceiling.",
                    "Trang Tien, Hanoi",
                    40, 12, 3,
                    new Look(Layout.Stage, Font.Imperial, Texture.Paper, "#7A5A16", "#F7F1E1", "#17130B", "One night. Six voices. Black tie.",
                        Surface.Classic, Corner.Sharp, Ornament.Filigree, Headline.Uppercase, "#D9B45B", "#0C0D12", "#F4ECD8"),
                    new Venue("Opera House Hall", 21.0243, 105.8576),
                    [TedStage, Audience],
                    [
                        new Tier("Balcony", 1_100_000m, 200),
                        new Tier("Stalls", 2_400_000m, 160),
                        new Tier("Box for four", 10_500_000m, 8)
                    ],
                    [
                        Section(Kind.Quotes, BlockStyle.Showcase, Tone.Inverted, items:
                        [
                            Item("A hall that breathes with the singer.", "Season programme, 2025")
                        ]),
                        Section(Kind.About),
                        Section(Kind.Speakers, BlockStyle.Cards, heading: "The voices", items:
                        [
                            Item("Mai Lan Pham", "Soprano"),
                            Item("Tuan Anh Le", "Tenor"),
                            Item("Elena Marchetti", "Mezzo-soprano")
                        ]),
                        Section(Kind.Schedule, BlockStyle.List, items:
                        [
                            Item("Overture", null, "19:00"),
                            Item("Interval with sparkling tea", null, "20:10"),
                            Item("Finale", null, "21:15")
                        ]),
                        Section(Kind.Venue, tone: Tone.Tinted)
                    ]),
                new Event(
                    "Workshops & Learning",
                    "Lacquer Painting Weekend",
                    "Two unhurried days: sanding, eggshell inlay and gold leaf, with a finished panel to take home.",
                    "Ba Dinh, Hanoi",
                    26, 2, 31,
                    new Look(Layout.Split, Font.Serif, Texture.Paper, "#8E2A3A", "#FAF3EC", "#241419", "Forty layers, two days, one panel.",
                        Surface.Gallery, Corner.Soft, Ornament.Botanical, Headline.Italic, "#F08C9B", "#1A0E12", "#F9ECEC"),
                    new Venue("Lacquer Studio", 21.0360, 105.8330),
                    [OrangeMural, PotteryTools],
                    [
                        new Tier("Weekend seat", 3_000_000m, 14)
                    ],
                    [
                        Section(Kind.About),
                        Section(Kind.Highlights, BlockStyle.List, items:
                        [
                            Item("All materials included"),
                            Item("Small group of fourteen"),
                            Item("Your panel ships home dry")
                        ]),
                        Section(Kind.Faq, tone: Tone.Tinted, items:
                        [
                            Item("Do I need experience?", null, null, "None at all."),
                            Item("Can I bring a child?", null, null, "From twelve years, with an adult.")
                        ]),
                        Section(Kind.Venue)
                    ])
            ]),
        Studio(
            "Saigon Signal",
            "saigon-signal",
            "Audio-visual nights on rooftops and in former factories. Local producers first.",
            "Ho Chi Minh City, Vietnam",
            "VN",
            new OrganizationLook(
                new Look(Layout.Stage, Font.AvantGarde, Texture.Scanlines, "#6A1FD0", "#F3EEFB", "#140A24", "Frequencies from the south.",
                    Surface.Glass, Corner.Soft, Ornament.Geometric, Headline.Uppercase, "#2DF5D0", "#07060F", "#E9FBF7"),
                OrganizationEventListStyle.Lineup,
                NeonTunnel,
                Location: "Ho Chi Minh City, Vietnam"),
            [
                new Event(
                    "Music Festivals",
                    "SIGNAL 07: Neon Monsoon",
                    "Four live audio-visual sets inside a tunnel of light. The rain is part of the score.",
                    "Thu Duc, Ho Chi Minh City",
                    9, 14, 7,
                    new Look(Layout.Stage, Font.AvantGarde, Texture.Scanlines, "#007A8C", "#EBF7F9", "#06171C", "Four sets. One tunnel. No encore.",
                        Surface.Glass, Corner.Soft, Ornament.Geometric, Headline.Uppercase, "#00F0FF", "#05060F", "#E6FBFF"),
                    new Venue("Factory 07", 10.8500, 106.7710),
                    [NeonTunnel, NeonShards, BlueMixer],
                    [
                        new Tier("First wave", 400_000m, 150),
                        new Tier("General", 550_000m, 350)
                    ],
                    [
                        Section(Kind.Lineup, BlockStyle.Showcase, Tone.Inverted, items:
                        [
                            Item("KHOI//WAVE", "Live AV", "22:00"),
                            Item("Linh Static", "Modular", "23:15"),
                            Item("Delta Bloom", "Bass", "00:30"),
                            Item("Mono Rail", "Closing set", "02:00")
                        ]),
                        Section(Kind.Countdown, tone: Tone.Accent),
                        Section(Kind.About),
                        Section(Kind.EntryRules, BlockStyle.List, items:
                        [
                            Item("18 and over"),
                            Item("No professional cameras")
                        ]),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Music Festivals",
                    "Rooftop Gradient",
                    "Slow house from golden hour to midnight above District 4.",
                    "District 4, Ho Chi Minh City",
                    16, 10, 7,
                    new Look(Layout.Cinematic, Font.Kinetic, Texture.Aurora, "#D1366B", "#FFF1EC", "#2A0F18", "Golden hour, then everything after.",
                        Surface.Glass, Corner.Rounded, Ornament.None, Headline.TitleCase, "#FF8AAE", "#1B0A1E", "#FFEAF0"),
                    new Venue("Sky Deck 4", 10.7590, 106.7040),
                    [WarmBar, CocktailPour, DjLights],
                    [
                        new Tier("Sunset entry", 350_000m, 180),
                        new Tier("Table for four", 2_250_000m, 20)
                    ],
                    [
                        Section(Kind.About),
                        Section(Kind.Numbers, tone: Tone.Accent, items:
                        [
                            Item("27", "floors up"),
                            Item("5", "selectors"),
                            Item("0", "set times posted")
                        ]),
                        Section(Kind.Highlights, BlockStyle.Cards, items:
                        [
                            Item("Sunset at 17:42"),
                            Item("Kitchen open until 22:00"),
                            Item("Rain cover for everyone")
                        ]),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Music Festivals",
                    "Bass Under the Bridge",
                    "A raw one-room sound-system night. Bring earplugs; we have spares.",
                    "Binh Thanh, Ho Chi Minh City",
                    30, 15, 8,
                    new Look(Layout.Brutalist, Font.Kinetic, Texture.Halftone, "#C2410C", "#F5F1E8", "#100F0D", "ONE ROOM. ONE STACK. LOUD.",
                        Surface.Brutal, Corner.Sharp, Ornament.Stamp, Headline.Uppercase, "#FF6B1A", "#0C0B0A", "#FBF3E8"),
                    new Venue("Bridge Yard", 10.8010, 106.7110),
                    [BlueRave, Turntable],
                    [
                        new Tier("Door price, now", 300_000m, 400)
                    ],
                    [
                        Section(Kind.Text, BlockStyle.Showcase, Tone.Inverted, heading: "House rules", body: "Look after each other. Phones in pockets. Water is free."),
                        Section(Kind.Lineup, BlockStyle.List, items:
                        [
                            Item("Trung Low", "Sound-system roots"),
                            Item("Pressure Unit", "Dubstep"),
                            Item("Hanh K", "Jungle")
                        ]),
                        Section(Kind.About),
                        Section(Kind.Venue, tone: Tone.Tinted)
                    ])
            ]),
        Studio(
            "Northline Conferences",
            "northline",
            "Practical conferences for people who build things. No sales talks on stage, ever.",
            "Copenhagen, Denmark",
            "DK",
            new OrganizationLook(
                new Look(Layout.Editorial, Font.Mono, Texture.Grid, "#1D4ED8", "#F4F6FA", "#0C1322", "Talks by the people who shipped it.",
                    Surface.Gallery, Corner.Rounded, Ornament.Geometric, Headline.TitleCase, "#7FA8FF", "#0A0F1A", "#EDF2FB"),
                OrganizationEventListStyle.Editorial,
                TedStage,
                Location: "Copenhagen, Denmark"),
            [
                new Event(
                    "Tech & Innovation",
                    "Systems at Scale 2027",
                    "Two tracks on databases, queues and the long tail of failure, with every slide deck published the same day.",
                    "Orestad, Copenhagen",
                    75, 8, 9,
                    new Look(Layout.Editorial, Font.Mono, Texture.Grid, "#1447E6", "#F5F7FB", "#0B1220", "What broke, and what we changed.",
                        Surface.Gallery, Corner.Rounded, Ornament.Geometric, Headline.TitleCase, "#86AEFF", "#090E18", "#EBF1FC"),
                    new Venue("Northline Hall", 55.6300, 12.5770),
                    [TedStage, LectureHall, Notebook],
                    [
                        new Tier("Conference pass", 2030m, 500),
                        new Tier("Team of five", 8750m, 40)
                    ],
                    [
                        Section(Kind.Numbers, tone: Tone.Inverted, items:
                        [
                            Item("24", "talks"),
                            Item("2", "tracks"),
                            Item("0", "sponsored talks")
                        ]),
                        Section(Kind.About),
                        Section(Kind.Speakers, BlockStyle.Cards, items:
                        [
                            Item("Ingrid Solberg", "Storage engineer"),
                            Item("Ravi Menon", "Reliability lead"),
                            Item("Chloe Martin", "Queue whisperer")
                        ]),
                        Section(Kind.Schedule, BlockStyle.List, Tone.Tinted, items:
                        [
                            Item("Registration", "Foyer", "08:30"),
                            Item("Opening: the outage we deserved", "Main", "09:15"),
                            Item("Lunch", null, "12:15"),
                            Item("Closing panel", "Main", "16:30")
                        ]),
                        Section(Kind.Sponsors, BlockStyle.Showcase, items:
                        [
                            Item("Fjord Cloud", null, "Gold"),
                            Item("Kernel Kaffe", null, "Coffee")
                        ]),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Tech & Innovation",
                    "Design Tokens Day",
                    "A single-track day about design systems: naming, theming and the politics of a button.",
                    "Norrebro, Copenhagen",
                    48, 8, 8,
                    new Look(Layout.Gallery, Font.Grotesk, Texture.None, "#B4232C", "#FFFFFF", "#141414", "One button. Nine opinions.",
                        Surface.Gallery, Corner.Rounded, Ornament.None, Headline.TitleCase, "#FF7A7F", "#131316", "#F4F4F6"),
                    new Venue("The Print Works", 55.6930, 12.5490),
                    [DeskFromAbove, Office],
                    [
                        new Tier("Day ticket", 1120m, 220)
                    ],
                    [
                        Section(Kind.About),
                        Section(Kind.Highlights, BlockStyle.Cards, Tone.Tinted, items:
                        [
                            Item("Live theming clinic"),
                            Item("Printed token atlas"),
                            Item("Vegetarian lunch")
                        ]),
                        Section(Kind.Speakers, BlockStyle.Showcase, items:
                        [
                            Item("Amara Nwosu", "Design systems lead"),
                            Item("Jonas Bech", "Type engineer")
                        ]),
                        Section(Kind.Faq, items:
                        [
                            Item("Is it recorded?", null, null, "Yes, free for everyone a week later.")
                        ]),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Tech & Innovation",
                    "Midnight Hardware Jam",
                    "Twelve hours, a table of parts and a deadline at dawn. Solder first, ask later.",
                    "Refshaleoen, Copenhagen",
                    33, 18, 12,
                    new Look(Layout.Poster, Font.Mono, Texture.Scanlines, "#0F7B3A", "#EFF7F0", "#07180D", "> make something blink",
                        Surface.Glass, Corner.Sharp, Ornament.Stamp, Headline.Uppercase, "#4DFF88", "#050B07", "#DDFBE6"),
                    new Venue("Hangar B", 55.6920, 12.6160),
                    [NightWork, LightLines],
                    [
                        new Tier("Maker seat", 240m, 96)
                    ],
                    [
                        Section(Kind.Countdown, tone: Tone.Inverted),
                        Section(Kind.Schedule, BlockStyle.List, items:
                        [
                            Item("Parts table opens", null, "19:00"),
                            Item("Pizza", null, "23:00"),
                            Item("Demos at sunrise", null, "06:00")
                        ]),
                        Section(Kind.About),
                        Section(Kind.EntryRules, BlockStyle.Cards, Tone.Accent, items:
                        [
                            Item("Bring a laptop"),
                            Item("Safety glasses are provided")
                        ]),
                        Section(Kind.Venue)
                    ])
            ]),
        Studio(
            "Little Comet Family Club",
            "little-comet",
            "Gentle weekend shows and workshops for children up to ten and the adults they bring.",
            "Leipzig, Germany",
            "DE",
            new OrganizationLook(
                new Look(Layout.Split, Font.Grotesk, Texture.Aurora, "#C2410C", "#FFF7E8", "#2B1A10", "Small seats, big stories.",
                    Surface.Poster, Corner.Soft, Ornament.Botanical, Headline.TitleCase, "#FFB86B", "#1F1626", "#FFF3E2"),
                OrganizationEventListStyle.Grid,
                null,
                Location: "Leipzig, Germany"),
            [
                new Event(
                    "Arts & Theatre",
                    "The Moon Who Lost Her Pyjamas",
                    "A forty-minute shadow play with songs, cushions on the floor and a very sleepy moon.",
                    "Plagwitz, Leipzig",
                    11, 9, 1,
                    new Look(Layout.Split, Font.Grotesk, Texture.Aurora, "#6D3FC0", "#F6F0FF", "#1F1433", "A bedtime story, told at ten in the morning.",
                        Surface.Poster, Corner.Soft, Ornament.Botanical, Headline.TitleCase, "#CDB0FF", "#17112B", "#F6F0FF"),
                    new Venue("Comet Theatre", 51.3270, 12.3330),
                    [],
                    [
                        new Tier("Child", 8m, 60),
                        new Tier("Grown-up", 10m, 60)
                    ],
                    [
                        Section(Kind.About),
                        Section(Kind.Numbers, tone: Tone.Accent, items:
                        [
                            Item("40", "minutes"),
                            Item("3+", "years"),
                            Item("1", "sleepy moon")
                        ]),
                        Section(Kind.EntryRules, BlockStyle.Cards, items:
                        [
                            Item("Snacks are welcome"),
                            Item("Leave and come back any time"),
                            Item("Prams park in the foyer")
                        ]),
                        Section(Kind.Venue, tone: Tone.Tinted)
                    ]),
                new Event(
                    "Workshops & Learning",
                    "Build a Cardboard City",
                    "Boxes, tape and a street plan. Everyone builds one house; by lunch there is a town.",
                    "Zentrum, Leipzig",
                    18, 9, 4,
                    new Look(Layout.Poster, Font.Kinetic, Texture.Halftone, "#0369A1", "#FFF9D6", "#10202B", "Mayors wanted. Age four and up.",
                        Surface.Poster, Corner.Soft, Ornament.Stamp, Headline.TitleCase, "#FFD84A", "#0B2233", "#FFFBE3"),
                    new Venue("Market Pavilion", 51.3400, 12.3750),
                    [],
                    [
                        new Tier("Family of four", 24m, 40),
                        new Tier("One builder", 8m, 40)
                    ],
                    [
                        Section(Kind.Highlights, BlockStyle.Showcase, Tone.Accent, items:
                        [
                            Item("Four hundred boxes"),
                            Item("A working cardboard tram"),
                            Item("Take your house home")
                        ]),
                        Section(Kind.About),
                        Section(Kind.Faq, items:
                        [
                            Item("Do adults have to help?", null, null, "They usually cannot be stopped.")
                        ]),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Music Festivals",
                    "First Concert: Strings and Giggles",
                    "A real string quartet, half an hour, and permission to dance.",
                    "Gohlis, Leipzig",
                    36, 9, 1,
                    new Look(Layout.Classical, Font.Serif, Texture.Paper, "#B03A6B", "#FFF5F6", "#2C1420", "Mozart, but you may wiggle.",
                        Surface.Gallery, Corner.Arch, Ornament.Botanical, Headline.Italic, "#FF9EC4", "#22121B", "#FFF0F5"),
                    new Venue("Garden Hall", 51.3610, 12.3660),
                    [Microphone],
                    [
                        new Tier("Family ticket", 20m, 70)
                    ],
                    [
                        Section(Kind.About),
                        Section(Kind.Lineup, BlockStyle.Cards, Tone.Tinted, items:
                        [
                            Item("Quartett Kleeblatt", "Strings"),
                            Item("Emma Roth", "Storyteller")
                        ]),
                        Section(Kind.Schedule, BlockStyle.List, items:
                        [
                            Item("Instrument petting zoo", null, "10:00"),
                            Item("Concert", null, "10:30")
                        ]),
                        Section(Kind.Venue)
                    ])
            ]),
        Studio(
            "Open Table Foundation",
            "open-table",
            "A neighbourhood kitchen that has served free hot meals every day since 2014.",
            "Rotterdam, Netherlands",
            "NL",
            new OrganizationLook(
                new Look(Layout.Editorial, Font.Serif, Texture.Paper, "#1F6F5C", "#F7F5EE", "#14211D", "Everyone eats. Nobody asks why.",
                    Surface.Classic, Corner.Soft, Ornament.None, Headline.TitleCase, "#7FD9BF", "#0E1A17", "#EDF6F2"),
                OrganizationEventListStyle.Editorial,
                MarketCooks,
                Location: "Rotterdam, Netherlands"),
            [
                new Event(
                    "Food & Drink",
                    "The Long Table Dinner",
                    "One table, two hundred metres, three courses cooked by volunteers. Every ticket pays for ten meals.",
                    "Katendrecht, Rotterdam",
                    28, 16, 4,
                    new Look(Layout.Editorial, Font.Serif, Texture.Paper, "#B4531A", "#FBF6EC", "#22170E", "Two hundred metres of dinner.",
                        Surface.Classic, Corner.Soft, Ornament.None, Headline.TitleCase, "#F5A25D", "#1A120B", "#FAF0E1"),
                    new Venue("Dockside Quay", 51.8990, 4.4800),
                    [MarketCooks, BreadSlices],
                    [
                        new Tier("Seat at the table", 45m, 240),
                        new Tier("Seat plus ten meals", 95m, 120)
                    ],
                    [
                        Section(Kind.Text, BlockStyle.Showcase, heading: "Why a table?", body: "Because it is hard to stay strangers when you pass the bread."),
                        Section(Kind.Numbers, tone: Tone.Accent, items:
                        [
                            Item("10", "meals per ticket"),
                            Item("200 m", "of table"),
                            Item("1.1 M", "meals since 2014")
                        ]),
                        Section(Kind.About),
                        Section(Kind.Sponsors, tone: Tone.Tinted, items:
                        [
                            Item("Harbour Bakery", null, "Bread"),
                            Item("Green Crate", null, "Vegetables")
                        ]),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Sports & Fitness",
                    "Run for the Pantry 5K",
                    "A flat, friendly five kilometres along the river. Walkers, prams and dogs finish too.",
                    "Kralingen, Rotterdam",
                    52, 8, 3,
                    new Look(Layout.Split, Font.Condensed, Texture.None, "#C0261C", "#FFF6F0", "#1F0F0C", "Five kilometres. Five hundred meals.",
                        Surface.Poster, Corner.Rounded, Ornament.Geometric, Headline.Uppercase, "#FF8370", "#1B0D0B", "#FFEFEA"),
                    new Venue("Kralingse Plas", 51.9330, 4.5140),
                    [Runners],
                    [
                        new Tier("Runner", 18m, 600),
                        new Tier("Family team", 40m, 120)
                    ],
                    [
                        Section(Kind.Countdown, tone: Tone.Accent),
                        Section(Kind.About),
                        Section(Kind.Schedule, BlockStyle.Cards, items:
                        [
                            Item("Bib pick-up", null, "08:30"),
                            Item("Start", null, "10:00"),
                            Item("Soup for all", null, "11:00")
                        ]),
                        Section(Kind.Quotes, BlockStyle.Showcase, Tone.Tinted, items:
                        [
                            Item("I came last and got the loudest cheer.", "Joost, 2025 walker")
                        ]),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Music Festivals",
                    "Carols on the Quay",
                    "A free sing-along with brass band and soup. Donations go to the winter kitchen.",
                    "Delfshaven, Rotterdam",
                    6, 17, 2,
                    new Look(Layout.Stage, Font.Editorial, Texture.Grain, "#8B1E2D", "#F6F1E7", "#1D1212", "Bring a voice. Any voice.",
                        Surface.Classic, Corner.Rounded, Ornament.Botanical, Headline.Italic, "#E9C46A", "#0F1F1A", "#F7F1E3"),
                    new Venue("Pilgrim Quay", 51.9060, 4.4470),
                    [Trumpet],
                    [
                        new Tier("Free place", 0m, 500)
                    ],
                    [
                        Section(Kind.About),
                        Section(Kind.Highlights, BlockStyle.List, items:
                        [
                            Item("Song sheets at the door"),
                            Item("Hot soup from six"),
                            Item("Brass band of twenty")
                        ]),
                        Section(Kind.Venue, tone: Tone.Tinted)
                    ])
            ]),
        Studio(
            "Red Corner Athletics",
            "red-corner",
            "Club nights, open meets and beginner leagues. If there is a scoreboard, we run it.",
            "Glasgow, United Kingdom",
            "GB",
            new OrganizationLook(
                new Look(Layout.Split, Font.Condensed, Texture.Scanlines, "#B91C1C", "#F6F3EF", "#140C0B", "Turn up. Tie up. Go.",
                    Surface.Brutal, Corner.Sharp, Ornament.Geometric, Headline.Uppercase, "#FF4B3E", "#0E0908", "#FBF1EC"),
                OrganizationEventListStyle.Lineup,
                ClimberWall,
                Location: "Glasgow, United Kingdom"),
            [
                new Event(
                    "Sports & Fitness",
                    "Boulder Battle Finals",
                    "Eight finalists, four problems, four minutes each. The wall is reset the night before.",
                    "Finnieston, Glasgow",
                    20, 17, 4,
                    new Look(Layout.Poster, Font.Condensed, Texture.Halftone, "#A16207", "#FFF8DC", "#191407", "FOUR PROBLEMS. NO EXCUSES.",
                        Surface.Brutal, Corner.Sharp, Ornament.Stamp, Headline.Uppercase, "#FFD21F", "#11100A", "#FFF8DC"),
                    new Venue("The Hangar Wall", 55.8600, -4.2880),
                    [ClimberWall, Climber],
                    [
                        new Tier("Standing", 16m, 300),
                        new Tier("Matside seat", 34m, 60)
                    ],
                    [
                        Section(Kind.Lineup, BlockStyle.Cards, Tone.Inverted, items:
                        [
                            Item("Isla Kerr", "Glasgow", "F1"),
                            Item("Mateo Ruiz", "Bilbao", "F2"),
                            Item("Yuna Sato", "Osaka", "F3")
                        ]),
                        Section(Kind.Countdown, tone: Tone.Accent),
                        Section(Kind.About),
                        Section(Kind.EntryRules, BlockStyle.List, items:
                        [
                            Item("Clean shoes on the mats"),
                            Item("No chalk in the stands")
                        ]),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Sports & Fitness",
                    "Dawn Regatta on the Clyde",
                    "Eights and fours at first light, breakfast rolls on the bank afterwards.",
                    "Glasgow Green, Glasgow",
                    64, 6, 6,
                    new Look(Layout.Cinematic, Font.Editorial, Texture.None, "#0E5A7A", "#F1F6F8", "#0A1A22", "Eight oars and a very early alarm.",
                        Surface.Gallery, Corner.Rounded, Ornament.None, Headline.Italic, "#8AD4F2", "#08141B", "#EAF5FA"),
                    new Venue("Boat House Bank", 55.8490, -4.2360),
                    [RowersDusk, RowersFromAbove, RowersWaves],
                    [
                        new Tier("Riverside", 12m, 400),
                        new Tier("Umpire launch", 60m, 10)
                    ],
                    [
                        Section(Kind.About),
                        Section(Kind.Numbers, tone: Tone.Tinted, items:
                        [
                            Item("06:10", "first start"),
                            Item("42", "crews"),
                            Item("900", "breakfast rolls")
                        ]),
                        Section(Kind.Schedule, BlockStyle.List, items:
                        [
                            Item("Fours", null, "06:10"),
                            Item("Eights", null, "08:00"),
                            Item("Finals", null, "10:30")
                        ]),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Sports & Fitness",
                    "City Mile Under Lights",
                    "One closed street, one mile, waves from beginners to sub-four hopefuls.",
                    "Merchant City, Glasgow",
                    85, 18, 3,
                    new Look(Layout.Stage, Font.Kinetic, Texture.Scanlines, "#4D7C0F", "#F4F8EA", "#0E1607", "1,609 metres. All of them loud.",
                        Surface.Poster, Corner.Sharp, Ornament.Geometric, Headline.Uppercase, "#C6F432", "#0A1206", "#F1F8E2"),
                    new Venue("High Street", 55.8590, -4.2420),
                    [Runners, CityFromAbove],
                    [
                        new Tier("Wave entry", 14m, 700)
                    ],
                    [
                        Section(Kind.Numbers, BlockStyle.Showcase, Tone.Accent, items:
                        [
                            Item("1,609", "metres"),
                            Item("12", "waves"),
                            Item("3:58", "course record")
                        ]),
                        Section(Kind.About),
                        Section(Kind.Faq, items:
                        [
                            Item("Can I walk it?", null, null, "Wave one is for you."),
                            Item("Is it timed?", null, null, "Every wave, chip on the bib.")
                        ]),
                        Section(Kind.Sponsors, tone: Tone.Tinted, items:
                        [
                            Item("Lace Lab", null, "Timing")
                        ]),
                        Section(Kind.Venue)
                    ])
            ]),
        Studio(
            "Salt and Ember",
            "salt-and-ember",
            "Fire cooking, natural wine and markets run by the people who grow the food.",
            "Porto, Portugal",
            "PT",
            new OrganizationLook(
                new Look(Layout.Gallery, Font.Serif, Texture.Grain, "#9F3A12", "#FAF1E6", "#22130B", "Everything touches the fire.",
                    Surface.Poster, Corner.Rounded, Ornament.Stamp, Headline.Italic, "#FF9A5A", "#170D08", "#FBEEDF"),
                OrganizationEventListStyle.Grid,
                BarrelCellar,
                Location: "Porto, Portugal"),
            [
                new Event(
                    "Food & Drink",
                    "Fire and Vine Supper",
                    "Six plates from one hearth, poured with six growers at the table.",
                    "Vila Nova de Gaia, Porto",
                    24, 18, 4,
                    new Look(Layout.Gallery, Font.Serif, Texture.Grain, "#8A1C3B", "#FAF0EE", "#230F15", "Six plates, six growers, one hearth.",
                        Surface.Poster, Corner.Rounded, Ornament.Stamp, Headline.Italic, "#FF8FA6", "#18090E", "#FBECEE"),
                    new Venue("Cellar 9", 41.1370, -8.6110),
                    [BarrelCellar, WineShelf, WineTunnel],
                    [
                        new Tier("Supper with pairing", 85m, 48),
                        new Tier("Supper, no alcohol", 65m, 16)
                    ],
                    [
                        Section(Kind.About),
                        Section(Kind.Schedule, BlockStyle.List, Tone.Tinted, heading: "The menu", items:
                        [
                            Item("Charred leek, almond", null, "Plate 1"),
                            Item("Octopus, potato, smoke", null, "Plate 3"),
                            Item("Burnt honey tart", null, "Plate 6")
                        ]),
                        Section(Kind.Speakers, BlockStyle.Showcase, items:
                        [
                            Item("Rita Azevedo", "Grower, Douro"),
                            Item("Nuno Pires", "Fire cook")
                        ]),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Food & Drink",
                    "Night Market at the Docks",
                    "Forty stalls, one long queue for the dumplings, and live percussion until late.",
                    "Matosinhos, Porto",
                    14, 17, 6,
                    new Look(Layout.Cinematic, Font.Condensed, Texture.Halftone, "#C2185B", "#FFF4E0", "#26100F", "Forty stalls. Bring a friend with elbows.",
                        Surface.Brutal, Corner.Rounded, Ornament.Stamp, Headline.Uppercase, "#FFC02E", "#1A0C10", "#FFF3DC"),
                    new Venue("Dock Hall", 41.1850, -8.6950),
                    [StreetKitchen, MarketFromAbove, MarketCooks],
                    [
                        new Tier("Entry", 5m, 900),
                        new Tier("Entry plus five tastes", 22m, 300)
                    ],
                    [
                        Section(Kind.Highlights, BlockStyle.Showcase, Tone.Accent, items:
                        [
                            Item("Dumplings until they run out"),
                            Item("Charcoal alley"),
                            Item("Children eat free before seven")
                        ]),
                        Section(Kind.About),
                        Section(Kind.Faq, items:
                        [
                            Item("Cash or card?", null, null, "Card at every stall."),
                            Item("Vegan options?", null, null, "Seventeen stalls.")
                        ]),
                        Section(Kind.Venue, tone: Tone.Tinted)
                    ]),
                new Event(
                    "Workshops & Learning",
                    "Sourdough for Night Owls",
                    "Mix at eight, fold at ten, bake at midnight, eat at one.",
                    "Bonfim, Porto",
                    31, 20, 5,
                    new Look(Layout.Split, Font.Editorial, Texture.Paper, "#7C5A12", "#FBF6EA", "#211A0C", "Bread keeps strange hours.",
                        Surface.Classic, Corner.Soft, Ornament.Botanical, Headline.TitleCase, "#EBC774", "#17120A", "#F9F1DE"),
                    new Venue("Ember Bakery", 41.1500, -8.5990),
                    [BreadHands, BreadLoaf, BreadSlices],
                    [
                        new Tier("Bench place", 58m, 12)
                    ],
                    [
                        Section(Kind.About),
                        Section(Kind.Schedule, BlockStyle.Cards, items:
                        [
                            Item("Mix", null, "20:00"),
                            Item("Fold and talk", null, "22:00"),
                            Item("Bake", null, "00:00")
                        ]),
                        Section(Kind.Highlights, BlockStyle.List, Tone.Tinted, items:
                        [
                            Item("Starter to take home"),
                            Item("Apron included")
                        ]),
                        Section(Kind.Venue)
                    ])
            ]),
        Studio(
            "Paper Moon Pictures",
            "paper-moon",
            "Repertory cinema, readings and a very small film festival with very long conversations.",
            "Lyon, France",
            "FR",
            new OrganizationLook(
                new Look(Layout.Editorial, Font.Editorial, Texture.Grain, "#B23A1E", "#F3EDE2", "#1A1512", "Films worth missing the last train for.",
                    Surface.Gallery, Corner.Sharp, Ornament.None, Headline.Italic, "#FF8D63", "#100F0E", "#F3ECDF"),
                OrganizationEventListStyle.Editorial,
                Screening,
                Location: "Lyon, France"),
            [
                new Event(
                    "Arts & Theatre",
                    "Seven Films About the Sea",
                    "A weekend of restored prints, from silent waves to last year storms, with introductions by the restorers.",
                    "Presqu ile, Lyon",
                    44, 16, 30,
                    new Look(Layout.Editorial, Font.Editorial, Texture.Grain, "#14607A", "#EEF1EC", "#101A1D", "Bring a jumper. It gets windy in there.",
                        Surface.Gallery, Corner.Sharp, Ornament.None, Headline.Italic, "#83CFE3", "#0B1214", "#EAF1EE"),
                    new Venue("Cinema Paper Moon", 45.7640, 4.8350),
                    [CameraBeach, Screening],
                    [
                        new Tier("Single film", 9m, 120),
                        new Tier("Weekend pass", 42m, 120)
                    ],
                    [
                        Section(Kind.Text, BlockStyle.Showcase, heading: "A note from the projectionist", body: "Two of these prints exist once. We will run them slowly and with clean hands."),
                        Section(Kind.Lineup, BlockStyle.List, heading: "The programme", items:
                        [
                            Item("The Harbour at Dawn", "1927, silent with piano", "Fri"),
                            Item("Salt Road", "1961", "Sat"),
                            Item("Undertow", "2024", "Sun")
                        ]),
                        Section(Kind.About),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Arts & Theatre",
                    "Open Mic for Quiet Writers",
                    "Five minutes, one lamp, no slam scores. Reading from your phone is allowed.",
                    "Croix-Rousse, Lyon",
                    8, 18, 3,
                    new Look(Layout.Classical, Font.Mono, Texture.Paper, "#3F3F46", "#FAFAF7", "#18181B", "Whispering is a valid style.",
                        Surface.Gallery, Corner.Sharp, Ornament.Geometric, Headline.TitleCase, "#D4D4D8", "#101012", "#F4F4F5"),
                    new Venue("Back Room", 45.7740, 4.8270),
                    [Microphone, Notebook],
                    [
                        new Tier("Listener", 6m, 50),
                        new Tier("Reader", 0m, 12)
                    ],
                    [
                        Section(Kind.About),
                        Section(Kind.EntryRules, BlockStyle.Cards, Tone.Tinted, items:
                        [
                            Item("Five minutes each"),
                            Item("Applause is optional"),
                            Item("No recordings")
                        ]),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Workshops & Learning",
                    "35 mm Street Photography Lab",
                    "Shoot a roll in the morning, develop it after lunch, argue about it over wine.",
                    "Vieux Lyon, Lyon",
                    58, 8, 9,
                    new Look(Layout.Gallery, Font.Grotesk, Texture.None, "#C2410C", "#FFF1E3", "#1C120A", "36 frames. Choose carefully.",
                        Surface.Brutal, Corner.Sharp, Ornament.Stamp, Headline.Uppercase, "#FF8A1F", "#14100C", "#FFF0DF"),
                    new Venue("Darkroom 12", 45.7620, 4.8270),
                    [CameraOrange, CameraPile],
                    [
                        new Tier("Lab place", 98m, 10)
                    ],
                    [
                        Section(Kind.Numbers, tone: Tone.Accent, items:
                        [
                            Item("36", "frames"),
                            Item("10", "people"),
                            Item("1", "darkroom")
                        ]),
                        Section(Kind.About),
                        Section(Kind.Highlights, BlockStyle.List, items:
                        [
                            Item("Film and chemistry included"),
                            Item("Loan cameras available"),
                            Item("Contact sheet to keep")
                        ]),
                        Section(Kind.Speakers, BlockStyle.Showcase, Tone.Tinted, items:
                        [
                            Item("Margaux Petit", "Photographer")
                        ]),
                        Section(Kind.Venue)
                    ])
            ]),
        Studio(
            "Fernwood Garden Society",
            "fernwood",
            "Glasshouse concerts, seed swaps and slow walks with people who know the Latin names.",
            "Edinburgh, United Kingdom",
            "GB",
            new OrganizationLook(
                new Look(Layout.Gallery, Font.Serif, Texture.Paper, "#2F6B3C", "#F5F4EA", "#15211A", "Slow evenings among the ferns.",
                    Surface.Classic, Corner.Arch, Ornament.Botanical, Headline.Italic, "#8FD19E", "#0D1711", "#EDF5EC"),
                OrganizationEventListStyle.Editorial,
                PotteryJar,
                Location: "Edinburgh, United Kingdom"),
            [
                new Event(
                    "Music Festivals",
                    "Glasshouse Nocturne",
                    "Solo piano and two hundred candles between palms that are older than the city tram.",
                    "Inverleith, Edinburgh",
                    22, 19, 2,
                    new Look(Layout.Classical, Font.Serif, Texture.Aurora, "#1F6F54", "#F1F6EF", "#10201A", "Piano, candles, condensation.",
                        Surface.Glass, Corner.Arch, Ornament.Botanical, Headline.Italic, "#9BE3C0", "#081511", "#EAF7F0"),
                    new Venue("Palm House", 55.9650, -3.2090),
                    [Audience],
                    [
                        new Tier("Garden chair", 38m, 140)
                    ],
                    [
                        Section(Kind.About),
                        Section(Kind.Quotes, BlockStyle.Showcase, Tone.Tinted, items:
                        [
                            Item("You could hear the leaves listening.", "Visitor book, 2025")
                        ]),
                        Section(Kind.Schedule, BlockStyle.List, items:
                        [
                            Item("Doors", null, "19:00"),
                            Item("Nocturnes", null, "19:30")
                        ]),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Workshops & Learning",
                    "The Great Seed Swap",
                    "Bring what you saved, take what you will sow. Beginners leave with a full envelope.",
                    "Leith, Edinburgh",
                    70, 10, 4,
                    new Look(Layout.Split, Font.Grotesk, Texture.Halftone, "#4D7C0F", "#FBFAE6", "#1A200C", "Swap a bean, meet a neighbour.",
                        Surface.Poster, Corner.Soft, Ornament.Botanical, Headline.TitleCase, "#C5E86C", "#121708", "#F7F9E2"),
                    new Venue("Leith Hall", 55.9750, -3.1700),
                    [],
                    [
                        new Tier("Swap table", 4m, 200)
                    ],
                    [
                        Section(Kind.Highlights, BlockStyle.Cards, Tone.Accent, items:
                        [
                            Item("Tomato corner"),
                            Item("Heritage beans"),
                            Item("Seed-saving clinic")
                        ]),
                        Section(Kind.About),
                        Section(Kind.Faq, items:
                        [
                            Item("I have no seeds. Can I come?", null, null, "Yes, that is the point.")
                        ]),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Workshops & Learning",
                    "Clay and Moss: Planter Workshop",
                    "Throw a small pot, glaze it green and plant it the week after.",
                    "Stockbridge, Edinburgh",
                    39, 13, 4,
                    new Look(Layout.Gallery, Font.Editorial, Texture.Grain, "#8A4B2A", "#F6F0E6", "#221710", "A pot with a reason.",
                        Surface.Gallery, Corner.Arch, Ornament.Botanical, Headline.TitleCase, "#E3A67E", "#17100B", "#F7EDE2"),
                    new Venue("Mews Pottery", 55.9580, -3.2110),
                    [PotteryJar, PotteryWheel, PotteryTools],
                    [
                        new Tier("Wheel place", 64m, 10)
                    ],
                    [
                        Section(Kind.About),
                        Section(Kind.Schedule, BlockStyle.Cards, Tone.Tinted, items:
                        [
                            Item("Throw", null, "Week 1"),
                            Item("Glaze", null, "Week 1"),
                            Item("Plant", null, "Week 2")
                        ]),
                        Section(Kind.Venue)
                    ])
            ]),
        Studio(
            "Pixel Arena",
            "pixel-arena",
            "Open brackets, retro cabinets and finals on a big screen. Everyone may enter.",
            "Warsaw, Poland",
            "DE",
            new OrganizationLook(
                new Look(Layout.Cinematic, Font.AvantGarde, Texture.Grid, "#7C22CE", "#F5F0FC", "#150A22", "Press start in person.",
                    Surface.Glass, Corner.Sharp, Ornament.Geometric, Headline.Uppercase, "#FF3DF2", "#0A0614", "#FBE9FF"),
                OrganizationEventListStyle.Lineup,
                NeonShards,
                Location: "Warsaw, Poland"),
            [
                new Event(
                    "Tech & Innovation",
                    "Grand Finals: Season Nine",
                    "Best of five on the big screen, with live casters and a crowd that knows every combo.",
                    "Wola, Warsaw",
                    34, 15, 7,
                    new Look(Layout.Cinematic, Font.AvantGarde, Texture.Grid, "#7E22CE", "#F4EDFD", "#160A24", "Two teams. Five maps. One cable tie.",
                        Surface.Glass, Corner.Sharp, Ornament.Geometric, Headline.Uppercase, "#FF49E1", "#0B0616", "#FCE8FF"),
                    new Venue("Arena Hall 3", 52.2330, 20.9800),
                    [ConfettiShow, NeonShards, CityFromAbove],
                    [
                        new Tier("Upper stand", 19m, 900),
                        new Tier("Floor", 39m, 300)
                    ],
                    [
                        Section(Kind.Lineup, BlockStyle.Showcase, Tone.Inverted, items:
                        [
                            Item("Night Heron", "Seed 1", "Finalist"),
                            Item("Copper Foxes", "Seed 4", "Finalist")
                        ]),
                        Section(Kind.Countdown, tone: Tone.Inverted),
                        Section(Kind.Numbers, tone: Tone.Accent, items:
                        [
                            Item("5", "maps"),
                            Item("1,200", "seats"),
                            Item("9th", "season")
                        ]),
                        Section(Kind.About),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Tech & Innovation",
                    "Retro Cabinet Sunday",
                    "Sixty restored machines on free play, and a repair bench you can watch.",
                    "Praga, Warsaw",
                    19, 10, 8,
                    new Look(Layout.Poster, Font.Mono, Texture.Scanlines, "#1D4ED8", "#FFFBE0", "#11142B", "INSERT NO COIN",
                        Surface.Brutal, Corner.Rounded, Ornament.Stamp, Headline.Uppercase, "#FFE14D", "#0D1033", "#FFFCE3"),
                    new Venue("Old Printing House", 52.2530, 21.0380),
                    [DjLaptop],
                    [
                        new Tier("Day pass", 12m, 350),
                        new Tier("Under twelve", 0m, 100)
                    ],
                    [
                        Section(Kind.About),
                        Section(Kind.Highlights, BlockStyle.Showcase, items:
                        [
                            Item("Sixty machines"),
                            Item("Tournament at three"),
                            Item("Repair bench")
                        ]),
                        Section(Kind.EntryRules, BlockStyle.List, Tone.Accent, items:
                        [
                            Item("Drinks stay off the cabinets")
                        ]),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Workshops & Learning",
                    "Make a Game in a Day",
                    "No code needed in the morning, a playable game by the evening.",
                    "Mokotow, Warsaw",
                    50, 8, 9,
                    new Look(Layout.Split, Font.AvantGarde, Texture.Aurora, "#0F766E", "#EEFBF8", "#0A1F1C", "Tiny games, large ambitions.",
                        Surface.Glass, Corner.Soft, Ornament.None, Headline.TitleCase, "#5EEAD4", "#06131A", "#E6FFFA"),
                    new Venue("Studio Loft", 52.1930, 21.0340),
                    [DeskFromAbove, Office],
                    [
                        new Tier("Seat", 48m, 32)
                    ],
                    [
                        Section(Kind.About),
                        Section(Kind.Schedule, BlockStyle.List, Tone.Tinted, items:
                        [
                            Item("Ideas on paper", null, "09:00"),
                            Item("Build", null, "11:00"),
                            Item("Play party", null, "17:00")
                        ]),
                        Section(Kind.Speakers, BlockStyle.Cards, items:
                        [
                            Item("Zofia Wrona", "Game designer")
                        ]),
                        Section(Kind.Venue)
                    ])
            ]),
        Studio(
            "Casa Adobe Studio",
            "casa-adobe",
            "A courtyard of kilns. Clay courses by day, small exhibitions by night.",
            "Oaxaca, Mexico",
            "US",
            new OrganizationLook(
                new Look(Layout.Brutalist, Font.Editorial, Texture.Paper, "#A8431B", "#FBEFE2", "#26140C", "Earth, water, fire, patience.",
                    Surface.Gallery, Corner.Soft, Ornament.Stamp, Headline.TitleCase, "#FF9C66", "#1B0E08", "#FCEBDC"),
                OrganizationEventListStyle.Grid,
                PotteryWheel,
                Location: "Oaxaca, Mexico"),
            [
                new Event(
                    "Workshops & Learning",
                    "Wheel Throwing Intensive",
                    "Five mornings, one wheel each, no distractions.",
                    "Jalatlaco, Oaxaca",
                    66, 15, 100,
                    new Look(Layout.Brutalist, Font.Editorial, Texture.Paper, "#9C3D15", "#FAEDE0", "#27150D", "Centre first. Everything else later.",
                        Surface.Gallery, Corner.Soft, Ornament.Stamp, Headline.TitleCase, "#FFA36F", "#1A0D07", "#FDEBDB"),
                    new Venue("Casa Adobe", 17.0670, -96.7150),
                    [PotteryWheel, PotteryTools],
                    [
                        new Tier("Five mornings", 240m, 8)
                    ],
                    [
                        Section(Kind.About),
                        Section(Kind.Schedule, BlockStyle.Cards, Tone.Tinted, items:
                        [
                            Item("Centring", null, "Day 1"),
                            Item("Cylinders", null, "Day 2"),
                            Item("Trimming", null, "Day 4"),
                            Item("Glaze and fire", null, "Day 5")
                        ]),
                        Section(Kind.Faq, items:
                        [
                            Item("What if my pots collapse?", null, null, "They will. That is day one.")
                        ]),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Arts & Theatre",
                    "Orange Is a Place: Exhibition Opening",
                    "New murals and ceramics by nine artists from the valley.",
                    "Centro, Oaxaca",
                    17, 0, 4,
                    new Look(Layout.Gallery, Font.AvantGarde, Texture.None, "#C2410C", "#FFFFFF", "#111111", "Nine artists, one colour.",
                        Surface.Brutal, Corner.Sharp, Ornament.None, Headline.TitleCase, "#FF7A1A", "#0F0F10", "#FAFAFA"),
                    new Venue("Sala Naranja", 17.0610, -96.7250),
                    [OrangeMural, GalleryVisitors, GalleryBench],
                    [
                        new Tier("Opening night", 10m, 180)
                    ],
                    [
                        Section(Kind.Text, BlockStyle.Showcase, Tone.Accent, heading: "Wall text", body: "Orange is not decoration here. It is dust, fruit, noon and memory."),
                        Section(Kind.About),
                        Section(Kind.Speakers, BlockStyle.List, heading: "Artists", items:
                        [
                            Item("Itzel Cruz", "Muralist"),
                            Item("Bruno Reyes", "Ceramics")
                        ]),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Music Festivals",
                    "Courtyard Son Jarocho",
                    "Harps, small guitars and a wooden platform for dancing feet.",
                    "Xochimilco, Oaxaca",
                    10, 1, 4,
                    new Look(Layout.Stage, Font.Condensed, Texture.Grain, "#0E7490", "#FFF6DF", "#1D160B", "The floor is the drum.",
                        Surface.Poster, Corner.Arch, Ornament.Filigree, Headline.Uppercase, "#FFB84D", "#0C1D22", "#FFF3DB"),
                    new Venue("Patio Azul", 17.0720, -96.7210),
                    [CityStage, Saxophone],
                    [
                        new Tier("Courtyard", 14m, 160)
                    ],
                    [
                        Section(Kind.Lineup, BlockStyle.Cards, Tone.Tinted, items:
                        [
                            Item("Los del Patio", "Harp and jarana"),
                            Item("Marisol Vega", "Voice and zapateado")
                        ]),
                        Section(Kind.About),
                        Section(Kind.Venue, tone: Tone.Tinted)
                    ])
            ]),
        Studio(
            "Blue Hour Rooms",
            "blue-hour",
            "Three listening rooms, one rule: conversations wait until the applause.",
            "Montreal, Canada",
            "CA",
            new OrganizationLook(
                new Look(Layout.Stage, Font.Serif, Texture.Grain, "#1E4E8C", "#F2F4F9", "#0F1728", "Come early. Stay blue.",
                    Surface.Glass, Corner.Soft, Ornament.Filigree, Headline.Italic, "#9CC2FF", "#0A1122", "#EEF3FD"),
                OrganizationEventListStyle.Lineup,
                Trumpet,
                Location: "Montreal, Canada"),
            [
                new Event(
                    "Music Festivals",
                    "Midnight Quartet Residency",
                    "The same four players, four Thursdays, never the same set.",
                    "Mile End, Montreal",
                    13, 3, 3,
                    new Look(Layout.Split, Font.Serif, Texture.Grain, "#A83B78", "#F6F0F5", "#1A1428", "Four Thursdays, no repeats.",
                        Surface.Glass, Corner.Soft, Ornament.Filigree, Headline.Italic, "#FF92D0", "#10152F", "#F3ECE0"),
                    new Venue("Room One", 45.5240, -73.6040),
                    [Saxophone, Trumpet],
                    [
                        new Tier("Table seat", 28m, 60),
                        new Tier("Bar stool", 16m, 25)
                    ],
                    [
                        Section(Kind.About),
                        Section(Kind.Lineup, BlockStyle.List, heading: "The four", items:
                        [
                            Item("Theo Laurent", "Tenor sax"),
                            Item("Nadia Osei", "Piano"),
                            Item("Sam Whitlock", "Bass"),
                            Item("Yuki Mori", "Drums")
                        ]),
                        Section(Kind.EntryRules, BlockStyle.Cards, Tone.Inverted, items:
                        [
                            Item("Phones on silent"),
                            Item("Two-hour tables")
                        ]),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Music Festivals",
                    "Vinyl Only: The Listening Party",
                    "One record, played whole, on the best speakers we could borrow.",
                    "Plateau, Montreal",
                    27, 0, 2,
                    new Look(Layout.Poster, Font.Imperial, Texture.None, "#8A5A00", "#FFF9EC", "#1C1608", "Side A. Silence. Side B.",
                        Surface.Classic, Corner.Rounded, Ornament.Geometric, Headline.TitleCase, "#F5C451", "#14110B", "#FFF6E0"),
                    new Venue("Room Two", 45.5220, -73.5780),
                    [Vinyl, VinylRecord],
                    [
                        new Tier("Armchair", 18m, 30)
                    ],
                    [
                        Section(Kind.Text, BlockStyle.Showcase, Tone.Inverted, heading: "Tonight on the platter", body: "We announce the record when the needle drops."),
                        Section(Kind.About),
                        Section(Kind.Venue)
                    ]),
                new Event(
                    "Food & Drink",
                    "Cocktails and Counterpoint",
                    "Five small drinks matched to five short pieces for piano and bass.",
                    "Old Port, Montreal",
                    55, 0, 3,
                    new Look(Layout.Cinematic, Font.Imperial, Texture.ArtDeco, "#0F5C5C", "#F1F5F1", "#0C1B1B", "Five pours in five keys.",
                        Surface.Glass, Corner.Arch, Ornament.Geometric, Headline.Uppercase, "#E6C068", "#08191A", "#F5EFDD"),
                    new Venue("Room Three", 45.5050, -73.5540),
                    [CocktailDark, CocktailPour, WarmBar],
                    [
                        new Tier("Tasting seat", 72m, 36)
                    ],
                    [
                        Section(Kind.About),
                        Section(Kind.Schedule, BlockStyle.List, Tone.Tinted, heading: "The programme", items:
                        [
                            Item("Gin in G major", null, "Pour 1"),
                            Item("Smoke in F minor", null, "Pour 3"),
                            Item("Nightcap in C", null, "Pour 5")
                        ]),
                        Section(Kind.Numbers, tone: Tone.Accent, items:
                        [
                            Item("5", "drinks"),
                            Item("5", "pieces"),
                            Item("36", "seats")
                        ]),
                        Section(Kind.Venue)
                    ])
            ])
    ];

    private static Organization Studio(string name, string slug, string description, string address, string countryCode, OrganizationLook look, Event[] events) =>
        new(
            "organizer@evently.local",
            name,
            slug,
            description,
            OrganizationSetup.Verified,
            new Seller(SellerEntityType.Business, $"{name} (sample)", countryCode, $"{countryCode}000000004", address, $"billing@{slug}.example", VatRegistered: true),
            events,
            look);

    private static EventContentBlockInput Section(
        Kind kind,
        BlockStyle style = BlockStyle.Auto,
        Tone tone = Tone.Plain,
        string? heading = null,
        string? body = null,
        EventContentItemInput[]? items = null) =>
        new(kind, style, tone, IsVisible: true, heading, body, items ?? []);

    private static EventContentItemInput Item(string title, string? subtitle = null, string? label = null, string? detail = null) =>
        new(title, subtitle, label, detail, ImageUrl: null, LinkUrl: null);
}
