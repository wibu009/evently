using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Refunds;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Domain.Events;
using FluentValidation;

namespace Evently.Modules.Ticketing.Application.Events.ChangeRefundPolicy;

/// <summary>Follows the refund policy the organizer set in the Events module.</summary>
public sealed record ChangeEventRefundPolicyCommand(Guid EventId, RefundPolicy RefundPolicy) : ICommand;

internal sealed class ChangeEventRefundPolicyCommandValidator : AbstractValidator<ChangeEventRefundPolicyCommand>
{
    public ChangeEventRefundPolicyCommandValidator()
    {
        RuleFor(c => c.EventId).NotEmpty();
        RuleFor(c => c.RefundPolicy).IsInEnum();
    }
}

internal sealed class ChangeEventRefundPolicyCommandHandler(IEventRepository eventRepository, IUnitOfWork unitOfWork)
    : ICommandHandler<ChangeEventRefundPolicyCommand>
{
    public async Task<Result> Handle(ChangeEventRefundPolicyCommand request, CancellationToken cancellationToken)
    {
        Event? @event = await eventRepository.GetAsync(request.EventId, cancellationToken);
        if (@event is null)
        {
            return Result.Failure(EventErrors.NotFound(request.EventId));
        }

        // A published event only ever becomes more generous, so an older message that arrives late changes nothing.
        if (request.RefundPolicy.IsAtLeastAsGenerousAs(@event.RefundPolicy))
        {
            @event.ChangeRefundPolicy(request.RefundPolicy);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
