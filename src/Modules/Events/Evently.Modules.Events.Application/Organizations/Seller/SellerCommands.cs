using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Data;
using Evently.Modules.Events.Application.Abstractions.Organizations;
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
    bool VatRegistered) : ICommand, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageFinance;
}

internal sealed class UpdateSellerProfileCommandHandler(
    IOrganizationRepository organizationRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork) : ICommandHandler<UpdateSellerProfileCommand>
{
    public async Task<Result> Handle(UpdateSellerProfileCommand request, CancellationToken cancellationToken)
    {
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
            request.VatRegistered);
        if (profile.IsFailure)
        {
            return profile;
        }

        organization.UpdateSeller(profile.Value, dateTimeProvider.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

/// <summary>
/// An owner accepts the seller agreement. The exact version, the person, the time and the client address are
/// kept on the organization (and the attempt in its audit log) as evidence of acceptance.
/// </summary>
public sealed record AcceptSellerAgreementCommand(Guid ActorId, Guid OrganizationId, string Version, string? IpAddress)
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

        Result accepted = organization.AcceptSellerAgreement(request.Version, request.ActorId, request.IpAddress, dateTimeProvider.UtcNow);
        if (accepted.IsFailure)
        {
            return accepted;
        }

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
    bool VatRegistered);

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
                ? new SellerDetailsResponse(s.EntityType.ToString(), s.LegalName, s.CountryCode, s.TaxId, s.Address, s.BillingEmail, s.VatRegistered)
                : null,
            SellerAgreement.CurrentVersion,
            organization.SellerAgreementVersion,
            organization.SellerAgreementAcceptedAtUtc,
            organization.CanSellPaidTickets,
            organization.SellerUpdatedAtUtc);
    }
}
