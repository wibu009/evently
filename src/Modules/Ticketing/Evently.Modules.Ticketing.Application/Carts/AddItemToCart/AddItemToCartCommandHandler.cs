using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Money;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Domain.Customers;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Revenue;

namespace Evently.Modules.Ticketing.Application.Carts.AddItemToCart;

internal sealed class AddItemToCartCommandHandler(
    CartService cartService,
    ICustomerRepository customerRepository,
    IEventRepository eventRepository,
    IOrganizationStatusStore organizationStatusStore,
    ISellerStore sellerStore,
    ISellerFeeAccountRepository sellerFeeAccountRepository,
    ITicketTypeRepository ticketTypeRepository,
    IDateTimeProvider dateTimeProvider)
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

        if (@event.TakenDown)
        {
            return Result.Failure(CartErrors.EventTakenDown);
        }

        if (@event.Canceled)
        {
            return Result.Failure(CartErrors.EventCanceled);
        }

        if (@event.HasEnded(dateTimeProvider.UtcNow))
        {
            return Result.Failure(CartErrors.EventEnded);
        }

        if (@event.SalesHeldForReview)
        {
            return Result.Failure(CartErrors.EventUnderReview);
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

        if (ticketType.Price > 0 && await sellerFeeAccountRepository.IsOrganizationBlockedAsync(@event.OrganizationId, cancellationToken))
        {
            return Result.Failure(CartErrors.OrganizerBillingBlocked);
        }

        // One organizer per cart: each order is paid to (and refunded by) exactly one organizer.
        Cart cart = await cartService.GetAsync(customer.Id, cancellationToken);
        if (cart.Items.Exists(i => i.OrganizationId != @event.OrganizationId))
        {
            return Result.Failure(CartErrors.DifferentOrganizer);
        }

        // One currency per cart: an order is charged as a single amount.
        CartItem? otherCurrency = cart.Items.Find(i => !Currencies.AreSame(i.Currency, ticketType.Currency));
        if (otherCurrency is not null)
        {
            return Result.Failure(CartErrors.DifferentCurrency(otherCurrency.Currency));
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
