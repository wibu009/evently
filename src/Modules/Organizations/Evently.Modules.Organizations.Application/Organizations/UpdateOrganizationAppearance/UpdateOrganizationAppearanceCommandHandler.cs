using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Design;
using Evently.Modules.Organizations.Application.Abstractions.Data;
using Evently.Modules.Organizations.Domain.Organizations;

namespace Evently.Modules.Organizations.Application.Organizations.UpdateOrganizationAppearance;

internal sealed class UpdateOrganizationAppearanceCommandHandler(
    IOrganizationRepository organizationRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateOrganizationAppearanceCommand>
{
    public async Task<Result> Handle(UpdateOrganizationAppearanceCommand request, CancellationToken cancellationToken)
    {
        Organization? organization = await organizationRepository.GetAsync(request.OrganizationId, cancellationToken);
        if (organization is null)
        {
            return Result.Failure(OrganizationErrors.NotFound(request.OrganizationId));
        }

        var design = new OrganizationPageDesign(
            new EventPageDesign(
                request.Layout,
                request.Typeface,
                request.Texture,
                request.AccentColor,
                request.BackgroundColor,
                request.ForegroundColor,
                request.Tagline,
                request.HeroBannerUrl,
                request.SurfaceStyle,
                request.CornerStyle,
                request.OrnamentStyle,
                request.HeadlineStyle,
                request.DarkAccentColor,
                request.DarkBackgroundColor,
                request.DarkForegroundColor),
            request.EventListStyle,
            request.LogoUrl,
            request.WebsiteUrl,
            request.Location);

        Result result = organization.UpdateAppearance(design);
        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
