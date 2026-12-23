using Evently.Common.Domain.Money;
using FluentValidation;

namespace Evently.Modules.Events.Application.Events.ChangeEventCurrency;

internal sealed class ChangeEventCurrencyCommandValidator : AbstractValidator<ChangeEventCurrencyCommand>
{
    public ChangeEventCurrencyCommandValidator()
    {
        RuleFor(x => x.EventId).NotEmpty();
        RuleFor(x => x.Currency)
            .Must(Currencies.IsSupported)
            .WithMessage("The currency is not supported");
    }
}
