using Evently.Modules.Events.Domain.Events;
using FluentValidation;

namespace Evently.Modules.Events.Application.Events.AddEventImage;

internal sealed class AddEventImageCommandValidator : AbstractValidator<AddEventImageCommand>
{
    public AddEventImageCommandValidator()
    {
        RuleFor(x => x.EventId).NotEmpty();
        RuleFor(x => x.ImageUrl).NotEmpty().MaximumLength(EventMedia.MaxUrlLength);
        RuleFor(x => x.Caption).MaximumLength(EventMedia.MaxCaptionLength);
        RuleFor(x => x.Kind).IsInEnum().When(x => x.Kind is not null);
    }
}
