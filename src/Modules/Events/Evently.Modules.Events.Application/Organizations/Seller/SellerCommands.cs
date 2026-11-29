using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Data;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Moderation;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Organizations.Seller;

/// <summary>Sets the seller of record's legal details (finance staff or owners).</summary>
public sealed record UpdateSellerProfileCommand(
    Guid ActorId,
    Guid OrganizationId,
    SellerEntityType EntityType,
    string LegalName,
    string CountryCode,
    string? TaxId,
    string Address,
    string BillingEmail,
    bool VatRegistered,
    string? TimeZone = null) : ICommand, IOrganizationScoped
{
    // Finance may correct address and billing email; the organization checks who may change the legal identity.
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageFinance;
}

internal sealed class UpdateSellerProfileCommandHandler(
    IOrganizationRepository organizationRepository,
    IBlockedIdentityRepository blockedIdentityRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork) : ICommandHandler<UpdateSellerProfileCommand>
{
    public async Task<Result> Handle(UpdateSellerProfileCommand request, CancellationToken cancellationToken)
    {
        if (await blockedIdentityRepository.IsBlockedAsync(BlockedIdentityKind.BillingEmail, request.BillingEmail, cancellationToken) ||
            (!string.IsNullOrWhiteSpace(request.TaxId) &&
             await blockedIdentityRepository.IsBlockedAsync(BlockedIdentityKind.TaxId, request.TaxId, cancellationToken)))
        {
            return Result.Failure(OrganizationErrors.IdentityBlocked);
        }

        Organization? organization = await organizationRepository.GetAsync(request.OrganizationId, cancellationToken);
        if (organization is null)
        {
            return Result.Failure(OrganizationErrors.NotFound(request.OrganizationId));
        }

        Result<SellerProfile> profile = SellerProfile.Create(
            request.EntityType,
            request.LegalName,
            request.CountryCode,
            request.TaxId,
            request.Address,
            request.BillingEmail,
            request.VatRegistered,
            request.TimeZone);
        if (profile.IsFailure)
        {
            return profile;
        }

        OrganizationRole role = organization.RoleOf(request.ActorId) ?? OrganizationRole.DoorStaff;
        Result updated = organization.UpdateSeller(profile.Value, role, dateTimeProvider.UtcNow);
        if (updated.IsFailure)
        {
            return updated;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

/// <summary>
/// An owner accepts the seller agreement. The exact version, the person, the time and the client address are
/// kept on the organization (and the attempt in its audit log) as evidence of acceptance.
/// </summary>
public sealed record AcceptSellerAgreementCommand(
    Guid ActorId,
    Guid OrganizationId,
    string Version,
    string? TextSha256,
    string? IpAddress,
    string? UserAgent = null)
    : ICommand, IOrganizationScoped
{
    // Owners only: accepting binds the legal seller.
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageMembers;
}

internal sealed class AcceptSellerAgreementCommandHandler(
    IOrganizationRepository organizationRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork) : ICommandHandler<AcceptSellerAgreementCommand>
{
    public async Task<Result> Handle(AcceptSellerAgreementCommand request, CancellationToken cancellationToken)
    {
        Organization? organization = await organizationRepository.GetAsync(request.OrganizationId, cancellationToken);
        if (organization is null)
        {
            return Result.Failure(OrganizationErrors.NotFound(request.OrganizationId));
        }

        Result<SellerAgreementAcceptance> accepted = organization.AcceptSellerAgreement(
            request.Version, request.TextSha256, request.ActorId, request.IpAddress, request.UserAgent, dateTimeProvider.UtcNow);
        if (accepted.IsFailure)
        {
            return accepted;
        }

        organizationRepository.InsertAgreementAcceptance(accepted.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

public sealed record GetSellerProfileQuery(Guid ActorId, Guid OrganizationId) : IQuery<SellerProfileResponse>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ViewSales;
}

public sealed record SellerProfileResponse(
    SellerDetailsResponse? Seller,
    string CurrentAgreementVersion,
    string? AcceptedAgreementVersion,
    DateTime? AgreementAcceptedAtUtc,
    bool CanSellPaidTickets,
    DateTime? UpdatedAtUtc);

public sealed record SellerDetailsResponse(
    string EntityType,
    string LegalName,
    string CountryCode,
    string? TaxId,
    string Address,
    string BillingEmail,
    bool VatRegistered,
    string TimeZone);

internal sealed class GetSellerProfileQueryHandler(IOrganizationRepository organizationRepository)
    : IQueryHandler<GetSellerProfileQuery, SellerProfileResponse>
{
    public async Task<Result<SellerProfileResponse>> Handle(GetSellerProfileQuery request, CancellationToken cancellationToken)
    {
        Organization? organization = await organizationRepository.GetAsync(request.OrganizationId, cancellationToken);
        if (organization is null)
        {
            return Result.Failure<SellerProfileResponse>(OrganizationErrors.NotFound(request.OrganizationId));
        }

        return new SellerProfileResponse(
            organization.Seller is { } s
                ? new SellerDetailsResponse(s.EntityType.ToString(), s.LegalName, s.CountryCode, s.TaxId, s.Address, s.BillingEmail, s.VatRegistered, s.TimeZone)
                : null,
            SellerAgreement.CurrentVersion,
            organization.SellerAgreementVersion,
            organization.SellerAgreementAcceptedAtUtc,
            organization.CanSellPaidTickets,
            organization.SellerUpdatedAtUtc);
    }
}

/// <summary>The current seller agreement as Studio must display it, with the hash an acceptance has to quote.</summary>
public sealed record GetSellerAgreementQuery : IQuery<SellerAgreementResponse>;

public sealed record SellerAgreementResponse(string Version, string TextSha256, IReadOnlyList<SellerAgreementClause> Clauses);

internal sealed class GetSellerAgreementQueryHandler : IQueryHandler<GetSellerAgreementQuery, SellerAgreementResponse>
{
    public Task<Result<SellerAgreementResponse>> Handle(GetSellerAgreementQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(Result.Success(new SellerAgreementResponse(SellerAgreement.CurrentVersion, SellerAgreement.TextSha256, SellerAgreement.Clauses)));
}
