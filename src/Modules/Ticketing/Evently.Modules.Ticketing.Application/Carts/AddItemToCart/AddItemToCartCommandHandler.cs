using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Domain.Customers;
using Evently.Modules.Ticketing.Domain.Events;

namespace Evently.Modules.Ticketing.Application.Carts.AddItemToCart;

internal sealed class AddItemToCartCommandHandler(
    CartService cartService,
    ICustomerRepository customerRepository,
    IEventRepository eventRepository,
    IOrganizationStatusStore organizationStatusStore,
    ISellerStore sellerStore,
    ITicketTypeRepository ticketTypeRepository)
    : ICommandHandler<AddItemToCartCommand>
{
    public async Task<Result> Handle(AddItemToCartCommand request, CancellationToken cancellationToken)
    {
        // 1. Get customer
        Customer? customer = await customerRepository.GetAsync(request.CustomerId, cancellationToken);
        if (customer is null)
        {
            return Result.Failure(CustomerErrors.NotFound(request.CustomerId));
        }
        
        // 2. Get ticket type
        TicketType? ticketType = await ticketTypeRepository.GetAsync(request.TicketTypeId, cancellationToken);
        if (ticketType is null)
        {
            return Result.Failure(TicketTypeErrors.NotFound(request.TicketTypeId));
        }
        
        if (ticketType.AvailableQuantity < request.Quantity)
        {
            return Result.Failure(TicketTypeErrors.NotEnoughQuantity(ticketType.AvailableQuantity));
        }
        
        Event? @event = await eventRepository.GetAsync(ticketType.EventId, cancellationToken);
        if (@event is null)
        {
            return Result.Failure(TicketTypeErrors.NotFound(request.TicketTypeId));
        }

        if (await organizationStatusStore.IsSuspendedAsync(@event.OrganizationId, cancellationToken))
        {
            return Result.Failure(CartErrors.OrganizerSuspended);
        }

        // The organizer is the seller of record: no payment is taken before its legal seller is on file.
        if (ticketType.Price > 0 && !await sellerStore.CanSellPaidTicketsAsync(@event.OrganizationId, cancellationToken))
        {
            return Result.Failure(CartErrors.SellerNotReady);
        }

        // One organizer per cart: each order is paid to (and refunded by) exactly one organizer.
        Cart cart = await cartService.GetAsync(customer.Id, cancellationToken);
        if (cart.Items.Exists(i => i.OrganizationId != @event.OrganizationId))
        {
            return Result.Failure(CartErrors.DifferentOrganizer);
        }

        // A tier's per-order limit counts what is already in the cart (it becomes one order).
        decimal inCart = cart.Items.Where(i => i.TicketTypeId == ticketType.Id).Sum(i => i.Quantity);
        Result withinLimit = ticketType.CheckOrderLimit(inCart + request.Quantity);
        if (withinLimit.IsFailure)
        {
            return withinLimit;
        }

        // 3. Add item to cart
        var cartItem = new CartItem
        {
            TicketTypeId = ticketType.Id,
            OrganizationId = @event.OrganizationId,
            Price = ticketType.Price,
            Quantity = request.Quantity,
            Currency = ticketType.Currency
        };
        await cartService.AddItemAsync(customer.Id, cartItem, cancellationToken);
        
        return Result.Success();
    }
}
