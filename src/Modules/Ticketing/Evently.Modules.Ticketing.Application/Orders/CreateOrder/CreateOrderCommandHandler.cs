using System.Data.Common;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Application.Carts;
using Evently.Modules.Ticketing.Application.Payments.RefundPayment;
using Evently.Modules.Ticketing.Domain.Customers;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Domain.PromoCodes;
using Evently.Modules.Ticketing.Application.Statements;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Application.Orders.CreateOrder;

/// <summary>
/// Checkout — the step that starts the order fulfilment saga:
/// <list type="bullet">
/// <item>Reserves the ticket inventory transactionally (row locks prevent overselling).</item>
/// <item>Applies an optional promo code and creates the order in the <see cref="OrderStatus.Pending"/> state with a payment deadline.</item>
/// <item>Creates the payment in the <see cref="PaymentStatus.Pending"/> state for the net amount (fixed here, server-side).</item>
/// </list>
/// Nothing is charged here: the customer pays through a gateway session
/// (<see cref="Payments.StartPayment.StartPaymentCommand"/>). If the deadline passes first,
/// the saga releases the reserved inventory.
/// </summary>
internal sealed class CreateOrderCommandHandler(
    ICustomerRepository customerRepository,
    IOrderRepository orderRepository,
    ITicketTypeRepository ticketTypeRepository,
    IPaymentRepository paymentRepository,
    IPromoCodeRepository promoCodeRepository,
    IOrganizationStatusStore organizationStatusStore,
    ISellerStore sellerStore,
    CartService cartService,
    IDateTimeProvider dateTimeProvider,
    IPaymentGateway paymentGateway,
    IOptions<OrdersOptions> ordersOptions,
    IOptions<PlatformEntityOptions> platform,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreateOrderCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        await using DbTransaction transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        Customer? customer = await customerRepository.GetAsync(request.CustomerId, cancellationToken);
        if (customer is null)
        {
            return Result.Failure<Guid>(CustomerErrors.NotFound(request.CustomerId));
        }

        Cart cart = await cartService.GetAsync(request.CustomerId, cancellationToken);
        if (cart.Items.Count == 0)
        {
            return Result.Failure<Guid>(CartErrors.Empty);
        }

        Guid organizationId = cart.Items[0].OrganizationId;
        if (organizationId == Guid.Empty || cart.Items.Exists(i => i.OrganizationId != organizationId))
        {
            return Result.Failure<Guid>(OrderErrors.MixedOrganizers);
        }

        // A suspension that lands while tickets sit in a cart still stops the sale.
        if (await organizationStatusStore.IsSuspendedAsync(organizationId, cancellationToken))
        {
            return Result.Failure<Guid>(CartErrors.OrganizerSuspended);
        }

        if (cart.Items.Exists(i => i.Price > 0) && !await sellerStore.CanSellPaidTicketsAsync(organizationId, cancellationToken))
        {
            return Result.Failure<Guid>(CartErrors.SellerNotReady);
        }

        PromoCode? promoCode = null;
        if (!string.IsNullOrWhiteSpace(request.PromoCode))
        {
            // Codes only discount orders of the organizer that issued them.
            promoCode = await promoCodeRepository.GetByCodeAsync(organizationId, request.PromoCode.Trim(), cancellationToken);
            if (promoCode is null)
            {
                return Result.Failure<Guid>(PromoCodeErrors.NotFoundByCode(request.PromoCode.Trim()));
            }
        }

        DateTime utcNow = dateTimeProvider.UtcNow;
        DateTime paymentDueUtc = utcNow.AddMinutes(ordersOptions.Value.PaymentTimeoutMinutes);

        var order = Order.Create(customer, organizationId, utcNow, paymentDueUtc);

        foreach (CartItem cartItem in cart.Items)
        {
            TicketType? ticketType;
            try
            {
                // Row lock on the stock, held until this transaction commits.
                ticketType = await ticketTypeRepository.GetWithLockAsync(cartItem.TicketTypeId, cancellationToken);
            }
            catch (TicketTypeBusyException)
            {
                return Result.Failure<Guid>(OrderErrors.InventoryBusy);
            }

            if (ticketType is null)
            {
                return Result.Failure<Guid>(TicketTypeErrors.NotFound(cartItem.TicketTypeId));
            }

            // The limit may have dropped (or the cart been edited elsewhere) since the items were added.
            Result withinLimit = ticketType.CheckOrderLimit(cart.Items.Where(i => i.TicketTypeId == ticketType.Id).Sum(i => i.Quantity));
            if (withinLimit.IsFailure)
            {
                return Result.Failure<Guid>(withinLimit.Error);
            }

            Result result = ticketType.UpdateQuantity(cartItem.Quantity);
            if (result.IsFailure)
            {
                return Result.Failure<Guid>(result.Error);
            }

            order.AddItem(ticketType, cartItem.Quantity, ticketType.Price, ticketType.Currency);
        }

        if (promoCode is not null)
        {
            if (promoCode.Currency != order.Currency)
            {
                return Result.Failure<Guid>(PromoCodeErrors.CurrencyMismatch(promoCode.Currency, order.Currency));
            }

            Result<decimal> discountResult = promoCode.CalculateDiscount(order.TotalPrice, dateTimeProvider.UtcNow);
            if (discountResult.IsFailure)
            {
                return Result.Failure<Guid>(discountResult.Error);
            }

            Result applyResult = order.ApplyPromoCode(promoCode.Id, discountResult.Value);
            if (applyResult.IsFailure)
            {
                return Result.Failure<Guid>(applyResult.Error);
            }
        }

        // Freeze who sold this order: documents print this snapshot, never today's seller details.
        SellerSnapshot? seller = await sellerStore.GetAsync(organizationId, cancellationToken);
        order.FreezeSellerSnapshot(DocumentParties.Freeze(seller, platform.Value, utcNow));

        orderRepository.Insert(order);

        bool isFree = order.NetPrice == decimal.Zero;

        var payment = Payment.Create(
            order,
            order.NetPrice,
            order.Currency,
            isFree ? GatewayRefund.NoGatewayProvider : paymentGateway.Provider,
            utcNow);

        paymentRepository.Insert(payment);

        if (isFree)
        {
            // Nothing to collect (e.g. a 100% promo code): the order is paid on the spot.
            _ = payment.Succeed($"free_{payment.Id:N}", utcNow);
            _ = order.MarkAsPaid();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        await cartService.ClearAsync(request.CustomerId, cancellationToken);

        return order.Id;
    }
}
