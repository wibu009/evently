using Evently.Common.Application.Messaging;

namespace Evently.Modules.Ticketing.Application.Revenue.GetPlatformRevenue;

/// <summary>Evently's own earnings: fees collected per organization in a calendar year (Console).</summary>
public sealed record GetPlatformRevenueQuery(int Year) : IQuery<IReadOnlyList<PlatformRevenueResponse>>;

public sealed record PlatformRevenueResponse(Guid OrganizationId, string Currency, decimal Gross, decimal Fees, decimal TicketsSold, int Orders);
