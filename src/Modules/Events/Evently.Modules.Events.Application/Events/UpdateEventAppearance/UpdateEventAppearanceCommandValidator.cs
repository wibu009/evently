using Evently.Common.Domain.Design;
using FluentValidation;

namespace Evently.Modules.Events.Application.Events.UpdateEventAppearance;

internal sealed class UpdateEventAppearanceCommandValidator : AbstractValidator<UpdateEventAppearanceCommand>
{
    private const string HexColor = "^#[0-9a-fA-F]{6}$";

    public UpdateEventAppearanceCommandValidator()
    {
        RuleFor(x => x.EventId).NotEmpty();
        RuleFor(x => x.Layout).IsInEnum();
        RuleFor(x => x.Typeface).IsInEnum();
        RuleFor(x => x.Texture).IsInEnum();
        RuleFor(x => x.SurfaceStyle).IsInEnum();
        RuleFor(x => x.CornerStyle).IsInEnum();
        RuleFor(x => x.OrnamentStyle).IsInEnum();
        RuleFor(x => x.HeadlineStyle).IsInEnum();
        RuleFor(x => x.AccentColor).Matches(HexColor).When(x => !string.IsNullOrWhiteSpace(x.AccentColor));
        RuleFor(x => x.BackgroundColor).Matches(HexColor).When(x => !string.IsNullOrWhiteSpace(x.BackgroundColor));
        RuleFor(x => x.ForegroundColor).Matches(HexColor).When(x => !string.IsNullOrWhiteSpace(x.ForegroundColor));
        RuleFor(x => x.DarkAccentColor).Matches(HexColor).When(x => !string.IsNullOrWhiteSpace(x.DarkAccentColor));
        RuleFor(x => x.DarkBackgroundColor).Matches(HexColor).When(x => !string.IsNullOrWhiteSpace(x.DarkBackgroundColor));
        RuleFor(x => x.DarkForegroundColor).Matches(HexColor).When(x => !string.IsNullOrWhiteSpace(x.DarkForegroundColor));
        RuleFor(x => x.Tagline).MaximumLength(EventPageDesign.MaxTaglineLength);
        RuleFor(x => x.HeroBannerUrl).MaximumLength(EventMedia.MaxUrlLength);
    }
}
