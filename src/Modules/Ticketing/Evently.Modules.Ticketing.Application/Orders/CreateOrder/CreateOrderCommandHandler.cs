using System.Data.Common;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Application.Carts;
using Evently.Modules.Ticketing.Application.Revenue;
using Evently.Modules.Ticketing.Application.Statements;
using Evently.Modules.Ticketing.Domain.Customers;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Domain.PromoCodes;
using Evently.Modules.Ticketing.Domain.Revenue;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Application.Orders.CreateOrder;

internal sealed class CreateOrderCommandHandler(
    ICustomerRepository customerRepository,
    IOrderRepository orderRepository,
    IEventRepository eventRepository,
    ITicketTypeRepository ticketTypeRepository,
    IPaymentConnectionReplicaStore connectionReplicaStore,
    IOrderPaymentReplicaStore paymentReplicaStore,
    IPromoCodeRepository promoCodeRepository,
    IOrganizationStatusStore organizationStatusStore,
    ISellerStore sellerStore,
    ISellerFeeAccountRepository sellerFeeAccountRepository,
    CartService cartService,
    IDateTimeProvider dateTimeProvider,
    IPaymentsServiceClient paymentsServiceClient,
    IOptions<OrdersOptions> ordersOptions,
    IOptions<TicketingPaymentsOptions> ticketingPaymentsOptions,
    IOptions<PlatformEntityOptions> platform,
    IOptions<PlatformFeeOptions> feeOptions,
    IRevenueLedgerRepository ledger,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreateOrderCommand, Guid>
{
    private const string NoGatewayProvider = "none";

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

        if (await organizationStatusStore.IsSuspendedAsync(organizationId, cancellationToken))
        {
            return Result.Failure<Guid>(CartErrors.OrganizerSuspended);
        }

        if (cart.Items.Exists(i => i.Price > 0) && !await sellerStore.CanSellPaidTicketsAsync(organizationId, cancellationToken))
        {
            return Result.Failure<Guid>(CartErrors.SellerNotReady);
        }

        if (cart.Items.Exists(i => i.Price > 0) && await sellerFeeAccountRepository.IsOrganizationBlockedAsync(organizationId, cancellationToken))
        {
            return Result.Failure<Guid>(CartErrors.OrganizerBillingBlocked);
        }

        PromoCode? promoCode = null;
        if (!string.IsNullOrWhiteSpace(request.PromoCode))
        {
            promoCode = await promoCodeRepository.GetByCodeAsync(organizationId, request.PromoCode.Trim(), cancellationToken);
            if (promoCode is null)
            {
                return Result.Failure<Guid>(PromoCodeErrors.NotFoundByCode(request.PromoCode.Trim()));
            }
        }

        DateTime utcNow = dateTimeProvider.UtcNow;
        DateTime paymentDueUtc = utcNow.AddMinutes(ordersOptions.Value.PaymentTimeoutMinutes);

        var order = Order.Create(customer, organizationId, utcNow, paymentDueUtc);
        HashSet<Guid> checkedEvents = [];

        foreach (CartItem cartItem in cart.Items)
        {
            TicketType? ticketType;
            try
            {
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

            if (checkedEvents.Add(ticketType.EventId))
            {
                Event? @event = await eventRepository.GetAsync(ticketType.EventId, cancellationToken);
                if (@event is { TakenDown: true })
                {
                    return Result.Failure<Guid>(OrderErrors.EventTakenDown);
                }

                if (@event is { Canceled: true })
                {
                    return Result.Failure<Guid>(OrderErrors.EventCanceled);
                }

                if (@event?.HasEnded(utcNow) == true)
                {
                    return Result.Failure<Guid>(CartErrors.EventEnded);
                }

                if (@event is { SalesHeldForReview: true })
                {
                    return Result.Failure<Guid>(OrderErrors.EventUnderReview);
                }
            }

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

            Result added = order.AddItem(ticketType, cartItem.Quantity, ticketType.Price, ticketType.Currency);
            if (added.IsFailure)
            {
                return Result.Failure<Guid>(added.Error);
            }
        }

        if (promoCode is not null)
        {
            Result<decimal> discountResult = promoCode.CalculateDiscount(order.TotalPrice, order.Currency, dateTimeProvider.UtcNow);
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

        SellerSnapshot? seller = await sellerStore.GetAsync(organizationId, cancellationToken);
        order.FreezeSellerSnapshot(DocumentParties.Freeze(seller, platform.Value, utcNow));

        bool isFree = order.NetPrice == decimal.Zero;
        PaymentConnectionReplica? connection = isFree
            ? null
            : await connectionReplicaStore.GetActiveForOrganizationAsync(organizationId, order.Currency, utcNow, cancellationToken);

        if (!isFree && connection is null && ticketingPaymentsOptions.Value.RequireOrganizerConnection)
        {
            return Result.Failure<Guid>(CartErrors.PaymentGatewayNotConfigured);
        }

        string provider = isFree
            ? NoGatewayProvider
            : connection?.Provider ?? ticketingPaymentsOptions.Value.PlatformProviderKey!;

        decimal? splitFee = connection is { SplitsPlatformFee: true }
            ? await PlatformFeeQuote.ForOrderAsync(order, ledger, feeOptions.Value.For(order.Currency), utcNow, cancellationToken)
            : null;

        Result<Guid> paymentResult = await paymentsServiceClient.CreatePaymentAsync(
            order.Id,
            organizationId,
            customer.Id,
            order.NetPrice,
            order.Currency,
            provider,
            connection?.Id,
            splitFee,
            order.PaymentDueUtc,
            cancellationToken);

        if (paymentResult.IsFailure)
        {
            return Result.Failure<Guid>(paymentResult.Error);
        }

        Guid paymentId = paymentResult.Value;

        if (isFree)
        {
            _ = order.MarkAsPaid();
        }

        orderRepository.Insert(order);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        if (isFree)
        {
            await paymentReplicaStore.MarkSucceededAsync(
                paymentId,
                order.Id,
                provider,
                connection?.Id,
                $"free_{paymentId:N}",
                order.NetPrice,
                splitFee,
                order.Currency,
                utcNow,
                cancellationToken);
        }
        else
        {
            await paymentReplicaStore.UpsertPendingAsync(
                paymentId,
                order.Id,
                provider,
                connection?.Id,
                order.NetPrice,
                splitFee,
                order.Currency,
                utcNow,
                cancellationToken);
        }

        await cartService.ClearAsync(request.CustomerId, cancellationToken);

        return order.Id;
    }
}
