using FluentValidation;

namespace Evently.Modules.Events.Application.Events.ChangeRefundPolicy;

internal sealed class ChangeRefundPolicyCommandValidator : AbstractValidator<ChangeRefundPolicyCommand>
{
    public ChangeRefundPolicyCommandValidator()
    {
        RuleFor(x => x.EventId).NotEmpty();
        RuleFor(x => x.RefundPolicy).IsInEnum();
    }
}
