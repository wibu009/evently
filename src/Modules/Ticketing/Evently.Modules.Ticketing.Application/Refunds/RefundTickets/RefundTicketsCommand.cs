using System.Data.Common;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Application.Refunds.RequestRefund;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Tickets;
using FluentValidation;

namespace Evently.Modules.Ticketing.Application.Refunds.RefundTickets;

/// <summary>
/// The organizer gives a buyer the money for chosen tickets back, whatever the policy says: used and passed-on tickets too.
/// </summary>
public sealed record RefundTicketsCommand(Guid ActorId, Guid OrganizationId, Guid OrderId, IReadOnlyCollection<Guid> TicketIds, string? Reason)
    : ICommand<RefundResponse>, IOrganizationScoped, IAuditTarget
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageFinance;

    public Guid AuditTargetId => OrderId;
}

internal sealed class RefundTicketsCommandValidator : AbstractValidator<RefundTicketsCommand>
{
    public RefundTicketsCommandValidator()
    {
        RuleFor(c => c.OrderId).NotEmpty();
        RuleFor(c => c.TicketIds).Must(RefundSelection.IsValid).WithMessage(RefundSelection.Message);
        RuleFor(c => c.Reason).MaximumLength(OrderRefund.MaxTextLength);
    }
}

internal sealed class RefundTicketsCommandHandler(OrderRefunder refunder, IUnitOfWork unitOfWork)
    : ICommandHandler<RefundTicketsCommand, RefundResponse>
{
    public async Task<Result<RefundResponse>> Handle(RefundTicketsCommand request, CancellationToken cancellationToken)
    {
        await using DbTransaction transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        RefundableOrder? current = await refunder.LockAsync(request.OrderId, cancellationToken);
        if (current is null || current.Order.OrganizationId != request.OrganizationId)
        {
            return Result.Failure<RefundResponse>(OrderErrors.NotFound(request.OrderId));
        }

        Result<IReadOnlyList<Ticket>> selected = RefundSelection.Pick(current, request.TicketIds);
        if (selected.IsFailure)
        {
            return Result.Failure<RefundResponse>(selected.Error);
        }

        Result<OrderRefund> refund = await refunder.GiveBackAsync(
            current, selected.Value, OrderRefundOrigin.Organizer, request.ActorId, request.Reason, null, cancellationToken);
        if (refund.IsFailure)
        {
            return Result.Failure<RefundResponse>(refund.Error);
        }

        await refunder.CommitAsync(transaction, cancellationToken);
        _ = await refunder.HandOverAsync(refund.Value, cancellationToken);

        return new RefundResponse(refund.Value.Id, refund.Value.Status.ToString(), refund.Value.Amount, refund.Value.Currency);
    }
}
