namespace Evently.Common.Domain.Money;

/// <summary>A currency tickets can be sold in.</summary>
/// <param name="Code">ISO 4217 code, upper case.</param>
/// <param name="Decimals">Digits after the decimal point an amount may have (0 for VND and JPY).</param>
/// <param name="LowestPrice">
/// Lowest price of a paid ticket, roughly half a US dollar: gateways refuse smaller charges, and it catches a price that
/// kept its number when the event changed currency (100 USD must not go on sale as 100 VND).
/// </param>
public sealed record Currency(string Code, int Decimals, decimal LowestPrice);

/// <summary>
/// The currencies Evently sells in, and how amounts in them are written. An amount is never converted: the buyer pays
/// in the currency of the event.
/// </summary>
public static class Currencies
{
    /// <summary>Used where nothing better is known (no seller country on file).</summary>
    public const string Default = "USD";

    /// <summary>Highest price of one ticket, in any currency: keeps totals far away from numeric limits.</summary>
    public const decimal HighestPrice = 1_000_000_000m;

    public static readonly IReadOnlyList<Currency> All =
    [
        new("USD", 2, 0.50m),
        new("EUR", 2, 0.50m),
        new("GBP", 2, 0.50m),
        new("CHF", 2, 0.50m),
        new("SEK", 2, 5m),
        new("NOK", 2, 5m),
        new("DKK", 2, 4m),
        new("CAD", 2, 0.50m),
        new("AUD", 2, 0.50m),
        new("NZD", 2, 0.50m),
        new("SGD", 2, 0.50m),
        new("HKD", 2, 4m),
        new("JPY", 0, 50m),
        new("KRW", 0, 500m),
        new("VND", 0, 10_000m),
        new("THB", 2, 15m),
        new("MYR", 2, 2m),
        new("PHP", 2, 25m),
        new("IDR", 2, 8_000m),
        new("INR", 2, 40m)
    ];

    private static readonly Dictionary<string, Currency> ByCode = All.ToDictionary(c => c.Code, StringComparer.Ordinal);

    private static readonly Dictionary<string, string> ByCountry = new(StringComparer.Ordinal)
    {
        ["AT"] = "EUR", ["BE"] = "EUR", ["BG"] = "EUR", ["CY"] = "EUR", ["DE"] = "EUR", ["EE"] = "EUR", ["ES"] = "EUR",
        ["FI"] = "EUR", ["FR"] = "EUR", ["GR"] = "EUR", ["HR"] = "EUR", ["IE"] = "EUR", ["IT"] = "EUR", ["LT"] = "EUR",
        ["LU"] = "EUR", ["LV"] = "EUR", ["MT"] = "EUR", ["NL"] = "EUR", ["PT"] = "EUR", ["SI"] = "EUR", ["SK"] = "EUR",
        ["GB"] = "GBP", ["CH"] = "CHF", ["LI"] = "CHF", ["SE"] = "SEK", ["NO"] = "NOK", ["DK"] = "DKK",
        ["US"] = "USD", ["CA"] = "CAD", ["AU"] = "AUD", ["NZ"] = "NZD", ["SG"] = "SGD", ["HK"] = "HKD",
        ["JP"] = "JPY", ["KR"] = "KRW", ["VN"] = "VND", ["TH"] = "THB", ["MY"] = "MYR", ["PH"] = "PHP",
        ["ID"] = "IDR", ["IN"] = "INR"
    };

    /// <summary>The code as it is stored and compared: trimmed, upper case.</summary>
    public static string Normalize(string? code) => (code ?? string.Empty).Trim().ToUpperInvariant();

    public static Currency? Find(string? code) => ByCode.GetValueOrDefault(Normalize(code));

    public static bool IsSupported(string? code) => Find(code) is not null;

    public static bool AreSame(string? first, string? second) =>
        string.Equals(Normalize(first), Normalize(second), StringComparison.Ordinal);

    /// <summary>The currency sellers of a country usually sell in; <see cref="Default"/> when it is not one of ours.</summary>
    public static string ForCountry(string? countryCode) =>
        ByCountry.GetValueOrDefault(Normalize(countryCode), Default);

    /// <summary>Rounds to the smallest unit of the currency (cents, or whole VND and JPY). Unknown codes keep two decimals.</summary>
    public static decimal Round(decimal amount, string? code) =>
        decimal.Round(amount, Find(code)?.Decimals ?? 2, MidpointRounding.AwayFromZero);

    /// <summary>Whether the amount can be written, and so charged, in the currency.</summary>
    public static bool IsExact(decimal amount, string? code) => Round(amount, code) == amount;
}
