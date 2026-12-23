using FluentValidation;

namespace Evently.Modules.Payments.Application.Payments.RefundOrderPayment;

internal sealed class RefundOrderPaymentCommandValidator : AbstractValidator<RefundOrderPaymentCommand>
{
    public RefundOrderPaymentCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(decimal.Zero).When(x => x.Amount.HasValue);
        RuleFor(x => x.RefundId).NotEmpty().When(x => x.Amount.HasValue).WithMessage("A refund of a given amount needs its own id");
    }
}
