using Evently.Modules.Ticketing.Domain.Revenue;

namespace Evently.Modules.Ticketing.Application.Revenue;

/// <summary>
/// Bound from <c>Ticketing:PlatformFees</c>. Defaults are the published plan; the money amounts of a currency can be
/// changed under <c>Ticketing:PlatformFees:Currencies:{code}</c>.
/// </summary>
public sealed class PlatformFeeOptions
{
    public decimal Rate { get; init; } = PlatformFeePolicy.DefaultRate;

    public decimal CapRate { get; init; } = PlatformFeePolicy.DefaultCapRate;

    public Dictionary<string, PlatformFeeAmountsOptions> Currencies { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Moved to <see cref="Currencies"/>; still bound so that an old setting stops the start instead of being ignored.</summary>
    public decimal? FreeRevenueThresholdPerYear { get; init; }

    /// <inheritdoc cref="FreeRevenueThresholdPerYear"/>
    public decimal? FixedPerPaidTicket { get; init; }

    public PlatformFeePolicy For(string currency)
    {
        var standard = PlatformFeePolicy.For(currency);
        PlatformFeeAmountsOptions? custom = Currencies.GetValueOrDefault(standard.Currency);

        return standard with
        {
            FreeRevenueThresholdPerYear = custom?.FreeRevenueThresholdPerYear ?? standard.FreeRevenueThresholdPerYear,
            FixedPerPaidTicket = custom?.FixedPerPaidTicket ?? standard.FixedPerPaidTicket,
            Rate = Rate,
            CapRate = CapRate
        };
    }

    public bool UsesMovedSettings() => FreeRevenueThresholdPerYear is not null || FixedPerPaidTicket is not null;

    public bool IsInRange() =>
        Rate is >= 0 and < 1 &&
        CapRate is >= 0 and < 1 &&
        Currencies.All(c =>
            Evently.Common.Domain.Money.Currencies.IsSupported(c.Key) &&
            c.Value.FreeRevenueThresholdPerYear is null or >= 0 &&
            c.Value.FixedPerPaidTicket is null or >= 0);
}

public sealed class PlatformFeeAmountsOptions
{
    public decimal? FreeRevenueThresholdPerYear { get; init; }

    public decimal? FixedPerPaidTicket { get; init; }
}
