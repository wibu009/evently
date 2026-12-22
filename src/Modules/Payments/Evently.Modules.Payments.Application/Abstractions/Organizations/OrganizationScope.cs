using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Payments.Application.Abstractions.Organizations;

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

public interface IPaymentScoped : IOrganizationRequest
{
    Guid PaymentId { get; }
}

/// <summary>Reads the actor's role from the membership replica, resolving the owning organization of a resource.</summary>
public interface IOrganizationAccessReader
{
    Task<OrganizationRoleGrant?> ForOrganizationAsync(Guid actorId, Guid organizationId, CancellationToken cancellationToken);

    Task<OrganizationRoleGrant?> ForPaymentAsync(Guid actorId, Guid paymentId, CancellationToken cancellationToken);

    /// <summary>Owner of the scoped resource regardless of the caller (to file denied attempts).</summary>
    Task<Guid?> OwnerOfAsync(IOrganizationRequest request, CancellationToken cancellationToken);
}

public interface IOrganizationStatusStore
{
    Task ApplyAsync(Guid organizationId, OrganizationStatus status, DateTime changedAtUtc, CancellationToken cancellationToken);
}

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
    string TimeZone);

public interface ISellerStore
{
    Task ApplyAsync(SellerSnapshot seller, DateTime changedAtUtc, CancellationToken cancellationToken);

    Task<SellerSnapshot?> GetAsync(Guid organizationId, CancellationToken cancellationToken);
}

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
