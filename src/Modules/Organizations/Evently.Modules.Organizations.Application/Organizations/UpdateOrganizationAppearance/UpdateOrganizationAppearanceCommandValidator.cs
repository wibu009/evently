using Evently.Common.Domain.Design;
using Evently.Modules.Organizations.Domain.Organizations;
using FluentValidation;

namespace Evently.Modules.Organizations.Application.Organizations.UpdateOrganizationAppearance;

internal sealed class UpdateOrganizationAppearanceCommandValidator : AbstractValidator<UpdateOrganizationAppearanceCommand>
{
    private const string HexColor = "^#[0-9a-fA-F]{6}$";

    public UpdateOrganizationAppearanceCommandValidator()
    {
        RuleFor(x => x.OrganizationId).NotEmpty();
        RuleFor(x => x.Layout).IsInEnum();
        RuleFor(x => x.Typeface).IsInEnum();
        RuleFor(x => x.Texture).IsInEnum();
        RuleFor(x => x.SurfaceStyle).IsInEnum();
        RuleFor(x => x.CornerStyle).IsInEnum();
        RuleFor(x => x.OrnamentStyle).IsInEnum();
        RuleFor(x => x.HeadlineStyle).IsInEnum();
        RuleFor(x => x.EventListStyle).IsInEnum();
        RuleFor(x => x.AccentColor).Matches(HexColor).When(x => !string.IsNullOrWhiteSpace(x.AccentColor));
        RuleFor(x => x.BackgroundColor).Matches(HexColor).When(x => !string.IsNullOrWhiteSpace(x.BackgroundColor));
        RuleFor(x => x.ForegroundColor).Matches(HexColor).When(x => !string.IsNullOrWhiteSpace(x.ForegroundColor));
        RuleFor(x => x.DarkAccentColor).Matches(HexColor).When(x => !string.IsNullOrWhiteSpace(x.DarkAccentColor));
        RuleFor(x => x.DarkBackgroundColor).Matches(HexColor).When(x => !string.IsNullOrWhiteSpace(x.DarkBackgroundColor));
        RuleFor(x => x.DarkForegroundColor).Matches(HexColor).When(x => !string.IsNullOrWhiteSpace(x.DarkForegroundColor));
        RuleFor(x => x.Tagline).MaximumLength(EventPageDesign.MaxTaglineLength);
        RuleFor(x => x.HeroBannerUrl).MaximumLength(EventMedia.MaxUrlLength);
        RuleFor(x => x.LogoUrl).MaximumLength(EventMedia.MaxUrlLength);
        RuleFor(x => x.WebsiteUrl).MaximumLength(EventMedia.MaxUrlLength);
        RuleFor(x => x.Location).MaximumLength(OrganizationPageDesign.MaxLocationLength);
    }
}
