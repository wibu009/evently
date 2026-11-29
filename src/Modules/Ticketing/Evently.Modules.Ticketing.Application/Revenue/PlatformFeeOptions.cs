using Evently.Modules.Ticketing.Domain.Revenue;

namespace Evently.Modules.Ticketing.Application.Revenue;

/// <summary>Bound from <c>Ticketing:PlatformFees</c>. Defaults are the published plan.</summary>
public sealed class PlatformFeeOptions
{
    public decimal FreeRevenueThresholdPerYear { get; init; } = PlatformFeePolicy.Default.FreeRevenueThresholdPerYear;

    public decimal Rate { get; init; } = PlatformFeePolicy.Default.Rate;

    public decimal FixedPerPaidTicket { get; init; } = PlatformFeePolicy.Default.FixedPerPaidTicket;

    public decimal CapRate { get; init; } = PlatformFeePolicy.Default.CapRate;

    public PlatformFeePolicy ToPolicy() => new(FreeRevenueThresholdPerYear, Rate, FixedPerPaidTicket, CapRate);
}
