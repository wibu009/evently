using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Money;
using Evently.Modules.Events.Application.Abstractions.Data;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Categories;
using Evently.Modules.Events.Domain.Events;
using MediatR;

namespace Evently.Modules.Events.Application.Events.CreateEvent;

internal sealed class CreateEventCommandHandler(
    IDateTimeProvider dateTimeProvider,
    IEventRepository eventRepository,
    ICategoryRepository categoryRepository,
    IOrganizationSalesSnapshotReader salesSnapshotReader,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreateEventCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateEventCommand request, CancellationToken cancellationToken)
    {
        if (request.StartAtUtc < dateTimeProvider.UtcNow)
        {
            return Result.Failure<Guid>(EventErrors.StartDateInPast);
        }
        
        Category? category = await categoryRepository.GetAsync(request.CategoryId, cancellationToken);
        
        if (category is null)
        {
            return Result.Failure<Guid>(CategoryErrors.NotFound(request.CategoryId));
        }

        string currency = request.Currency ?? Currencies.ForCountry(
            (await salesSnapshotReader.ForOrganizationAsync(request.OrganizationId, cancellationToken))?.SellerCountryCode);

        Result<Event> @event = Event.Create(
            category,
            request.OrganizationId,
            request.Title,
            request.Description,
            request.Location,
            request.StartAtUtc,
            request.EndAtUtc,
            currency);
        
        if (@event.IsFailure)
        {
            return Result.Failure<Guid>(@event.Error);
        }
        
        eventRepository.Insert(@event.Value);
        
        await unitOfWork.SaveChangesAsync(cancellationToken);
        
        return @event.Value.Id;
    }
}
