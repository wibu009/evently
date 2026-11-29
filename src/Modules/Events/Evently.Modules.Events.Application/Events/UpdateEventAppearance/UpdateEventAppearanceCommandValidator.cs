using Evently.Modules.Events.Domain.Events;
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
        RuleFor(x => x.AccentColor).Matches(HexColor).When(x => !string.IsNullOrWhiteSpace(x.AccentColor));
        RuleFor(x => x.BackgroundColor).Matches(HexColor).When(x => !string.IsNullOrWhiteSpace(x.BackgroundColor));
        RuleFor(x => x.ForegroundColor).Matches(HexColor).When(x => !string.IsNullOrWhiteSpace(x.ForegroundColor));
        RuleFor(x => x.Tagline).MaximumLength(EventPageDesign.MaxTaglineLength);
        RuleFor(x => x.HeroBannerUrl).MaximumLength(EventMedia.MaxUrlLength);
    }
}
