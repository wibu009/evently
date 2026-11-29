using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Ticketing.Application.Abstractions.Organizations;

/// <summary>An organizer-side request: the actor must hold <see cref="RequiredCapability"/> in the owning organization.</summary>
public interface IOrganizationRequest
{
    Guid ActorId { get; }

    OrganizationCapability RequiredCapability { get; }
}

public interface IOrganizationScoped : IOrganizationRequest
{
    Guid OrganizationId { get; }
}

public interface IEventScoped : IOrganizationRequest
{
    Guid EventId { get; }
}

public interface IPromoCodeScoped : IOrganizationRequest
{
    Guid PromoCodeId { get; }
}

public interface IPaymentScoped : IOrganizationRequest
{
    Guid PaymentId { get; }
}

/// <summary>Reads the actor's role from the membership replica, resolving the owning organization of a resource.</summary>
public interface IOrganizationAccessReader
{
    Task<OrganizationRoleGrant?> ForOrganizationAsync(Guid actorId, Guid organizationId, CancellationToken cancellationToken);

    Task<OrganizationRoleGrant?> ForEventAsync(Guid actorId, Guid eventId, CancellationToken cancellationToken);

    Task<OrganizationRoleGrant?> ForPromoCodeAsync(Guid actorId, Guid promoCodeId, CancellationToken cancellationToken);

    Task<OrganizationRoleGrant?> ForPaymentAsync(Guid actorId, Guid paymentId, CancellationToken cancellationToken);

    /// <summary>Owner of the scoped resource regardless of the caller (to file denied attempts).</summary>
    Task<Guid?> OwnerOfAsync(IOrganizationRequest request, CancellationToken cancellationToken);
}

/// <summary>Replica of organization statuses (suspension stops sales; verification sets fee billing mode).</summary>
public interface IOrganizationStatusStore
{
    Task ApplyAsync(Guid organizationId, OrganizationStatus status, DateTime changedAtUtc, CancellationToken cancellationToken);

    Task<bool> IsSuspendedAsync(Guid organizationId, CancellationToken cancellationToken);

    Task<bool> IsVerifiedAsync(Guid organizationId, CancellationToken cancellationToken);
}

/// <summary>The legal seller behind an organization, as replicated from the Events module.</summary>
public sealed record SellerSnapshot(
    Guid OrganizationId,
    string OrganizationName,
    int EntityType,
    string LegalName,
    string CountryCode,
    string? TaxId,
    string Address,
    string BillingEmail,
    bool VatRegistered,
    string? AcceptedAgreementVersion,
    string TimeZone)
{
    /// <summary>A legal seller who accepted the agreement version in force right now.</summary>
    public bool CanSellPaidTickets =>
        LegalName.Length > 0 && string.Equals(AcceptedAgreementVersion, Common.Domain.Organizations.SellerAgreementVersion.Current, StringComparison.Ordinal);
}

/// <summary>Replica of each organization's seller of record (applied last-writer-wins).</summary>
public interface ISellerStore
{
    Task ApplyAsync(SellerSnapshot seller, DateTime changedAtUtc, CancellationToken cancellationToken);

    /// <summary>False until the organization has a legal seller who accepted the current seller agreement.</summary>
    Task<bool> CanSellPaidTicketsAsync(Guid organizationId, CancellationToken cancellationToken);

    Task<SellerSnapshot?> GetAsync(Guid organizationId, CancellationToken cancellationToken);
}

/// <summary>Applies membership changes published by the Events module (idempotent, ignores stale messages).</summary>
public interface IOrganizationMembershipStore
{
    Task ApplyAsync(
        Guid organizationId,
        Guid userId,
        OrganizationRole role,
        bool isMember,
        DateTime changedAtUtc,
        CancellationToken cancellationToken);
}
