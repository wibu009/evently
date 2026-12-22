using Evently.Common.Domain.Design;
using Evently.Modules.Events.Domain.Events;
using FluentValidation;

namespace Evently.Modules.Events.Application.Events.UpdateEventContentBlocks;

internal sealed class UpdateEventContentBlocksCommandValidator : AbstractValidator<UpdateEventContentBlocksCommand>
{
    public UpdateEventContentBlocksCommandValidator()
    {
        RuleFor(x => x.EventId).NotEmpty();
        RuleFor(x => x.Blocks).NotNull().Must(b => b is null || b.Count <= Event.MaxContentBlocks)
            .WithMessage($"An event page can have at most {Event.MaxContentBlocks} sections");

        RuleForEach(x => x.Blocks).ChildRules(block =>
        {
            block.RuleFor(b => b.Kind).IsInEnum();
            block.RuleFor(b => b.Style).IsInEnum();
            block.RuleFor(b => b.Tone).IsInEnum();
            block.RuleFor(b => b.Heading).MaximumLength(EventContentBlock.MaxHeadingLength);
            block.RuleFor(b => b.Body).MaximumLength(EventContentBlock.MaxBodyLength);
            block.RuleFor(b => b.Items).NotNull().Must(i => i is null || i.Count <= EventContentBlock.MaxItems)
                .WithMessage($"A page section can have at most {EventContentBlock.MaxItems} entries");

            block.RuleForEach(b => b.Items).ChildRules(item =>
            {
                item.RuleFor(i => i.Title).NotEmpty().MaximumLength(EventContentItem.MaxTitleLength);
                item.RuleFor(i => i.Subtitle).MaximumLength(EventContentItem.MaxSubtitleLength);
                item.RuleFor(i => i.Label).MaximumLength(EventContentItem.MaxLabelLength);
                item.RuleFor(i => i.Detail).MaximumLength(EventContentItem.MaxDetailLength);
                item.RuleFor(i => i.ImageUrl).MaximumLength(EventMedia.MaxUrlLength);
                item.RuleFor(i => i.LinkUrl).MaximumLength(EventMedia.MaxUrlLength);
            });
        });
    }
}
