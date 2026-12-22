using FluentValidation;

namespace Evently.Modules.Ticketing.Application.Events.RefundPaymentsForEvent;

internal sealed class RefundPaymentsForEventCommandValidator : AbstractValidator<RefundPaymentsForEventCommand>
{
    public RefundPaymentsForEventCommandValidator()
    {
        RuleFor(x => x.EventId).NotEmpty();
    }
}
