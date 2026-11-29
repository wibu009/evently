using FluentValidation;

namespace Evently.Modules.Ticketing.Application.Orders.RequestOrderCancellation;

internal sealed class RequestOrderCancellationCommandValidator : AbstractValidator<RequestOrderCancellationCommand>
{
    public RequestOrderCancellationCommandValidator()
    {
        RuleFor(c => c.OrderId).NotEmpty();
        RuleFor(c => c.Reason).MaximumLength(300);
    }
}
