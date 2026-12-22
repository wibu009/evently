using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;

namespace Evently.Modules.Ticketing.Application.Revenue.GetOrganizationOrders;

/// <summary>
/// The organization's orders, newest first, with keyset pagination: pass the previous page's
/// <see cref="OrganizationOrdersPage.NextCursor"/> to continue (stable while new orders arrive).
/// </summary>
public sealed record GetOrganizationOrdersQuery(Guid ActorId, Guid OrganizationId, Guid? EventId, string? Cursor, int Limit = 25)
    : IQuery<OrganizationOrdersPage>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ViewSales;
}

public sealed record OrganizationOrdersPage(IReadOnlyList<OrganizationOrderResponse> Items, string? NextCursor);

/// <param name="BuyerEmail">Masked: <c>RevealBuyerEmailCommand</c> shows one in full, and that is logged.</param>
public sealed record OrganizationOrderResponse(
    Guid OrderId,
    string BuyerEmail,
    string BuyerName,
    string Status,
    decimal Total,
    decimal Discount,
    string Currency,
    decimal Tickets,
    DateTime CreatedAtUtc,
    Guid? PaymentId,
    string? PaymentStatus,
    decimal Refundable,
    decimal PlatformFee);
