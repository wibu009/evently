using Evently.Modules.Organizations.Domain.Organizations;
using FluentValidation;

namespace Evently.Modules.Organizations.Application.Organizations.CreateOrganization;

internal sealed class CreateOrganizationCommandValidator : AbstractValidator<CreateOrganizationCommand>
{
    public CreateOrganizationCommandValidator()
    {
        RuleFor(c => c.ActorId).NotEmpty();
        RuleFor(c => c.ActorEmail).NotEmpty().EmailAddress();
        RuleFor(c => c.Name).NotEmpty().MaximumLength(Organization.MaxNameLength);
        RuleFor(c => c.Slug).NotEmpty().MaximumLength(40);
    }
}
