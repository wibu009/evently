using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Domain.Events;
using FluentValidation;

namespace Evently.Modules.Ticketing.Application.TicketTypes.AddTicketType;

/// <summary>Puts a tier on sale that the organizer added after the event was published.</summary>
public sealed record AddTicketTypeCommand(
    Guid TicketTypeId,
    Guid EventId,
    string Name,
    decimal Price,
    string Currency,
    decimal Quantity,
    int MaxPerOrder) : ICommand;

internal sealed class AddTicketTypeCommandValidator : AbstractValidator<AddTicketTypeCommand>
{
    public AddTicketTypeCommandValidator()
    {
        RuleFor(c => c.TicketTypeId).NotEmpty();
        RuleFor(c => c.EventId).NotEmpty();
        RuleFor(c => c.Name).NotEmpty();
        RuleFor(c => c.Price).GreaterThanOrEqualTo(decimal.Zero);
        RuleFor(c => c.Currency).NotEmpty().Length(3);
        RuleFor(c => c.Quantity).GreaterThan(decimal.Zero);
    }
}

internal sealed class AddTicketTypeCommandHandler(
    IEventRepository eventRepository,
    ITicketTypeRepository ticketTypeRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<AddTicketTypeCommand>
{
    public async Task<Result> Handle(AddTicketTypeCommand request, CancellationToken cancellationToken)
    {
        // Fails (and is retried) while the event's own publication is still on the way.
        Event? @event = await eventRepository.GetAsync(request.EventId, cancellationToken);
        if (@event is null)
        {
            return Result.Failure(EventErrors.NotFound(request.EventId));
        }

        if (@event.WillNotHappen || await ticketTypeRepository.GetAsync(request.TicketTypeId, cancellationToken) is not null)
        {
            return Result.Success();
        }

        ticketTypeRepository.InsertRange(
        [
            TicketType.Create(
                request.TicketTypeId,
                request.EventId,
                request.Name,
                request.Price,
                request.Currency,
                request.Quantity,
                request.MaxPerOrder)
        ]);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
