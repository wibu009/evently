using FluentValidation;

namespace Evently.Modules.Ticketing.Application.Payments.StartPayment;

internal sealed class StartPaymentCommandValidator : AbstractValidator<StartPaymentCommand>
{
    public StartPaymentCommandValidator()
    {
        RuleFor(c => c.OrderId).NotEmpty();
        RuleFor(c => c.CustomerId).NotEmpty();
    }
}
