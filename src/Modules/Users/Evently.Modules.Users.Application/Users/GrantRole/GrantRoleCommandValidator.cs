using FluentValidation;

namespace Evently.Modules.Users.Application.Users.GrantRole;

internal sealed class GrantRoleCommandValidator : AbstractValidator<GrantRoleCommand>
{
    public GrantRoleCommandValidator()
    {
        RuleFor(c => c.Email).NotEmpty().EmailAddress();
        RuleFor(c => c.RoleName).NotEmpty();
    }
}
