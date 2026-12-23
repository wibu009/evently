using System.Data.Common;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Application.Refunds.RequestRefund;
using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Tickets;
using FluentValidation;

namespace Evently.Modules.Ticketing.Application.Refunds.AnswerRefundRequest;

/// <summary>The organizer agrees to a buyer's request: the tickets are voided and the money goes out.</summary>
public sealed record ApproveRefundRequestCommand(Guid ActorId, Guid OrganizationId, Guid RefundId, string? Note)
    : ICommand<RefundResponse>, IOrganizationScoped, IAuditTarget
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageFinance;

    public Guid AuditTargetId => RefundId;
}

/// <summary>The organizer turns a request down; the tickets stay valid and the buyer reads why.</summary>
public sealed record DeclineRefundRequestCommand(Guid ActorId, Guid OrganizationId, Guid RefundId, string Note)
    : ICommand, IOrganizationScoped, IAuditTarget
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageFinance;

    public Guid AuditTargetId => RefundId;
}

internal sealed class ApproveRefundRequestCommandValidator : AbstractValidator<ApproveRefundRequestCommand>
{
    public ApproveRefundRequestCommandValidator()
    {
        RuleFor(c => c.RefundId).NotEmpty();
        RuleFor(c => c.Note).MaximumLength(OrderRefund.MaxTextLength);
    }
}

internal sealed class DeclineRefundRequestCommandValidator : AbstractValidator<DeclineRefundRequestCommand>
{
    public DeclineRefundRequestCommandValidator()
    {
        RuleFor(c => c.RefundId).NotEmpty();
        RuleFor(c => c.Note).NotEmpty().MaximumLength(OrderRefund.MaxTextLength);
    }
}

internal sealed class ApproveRefundRequestCommandHandler(
    OrderRefunder refunder,
    IOrderRefundRepository refundRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ApproveRefundRequestCommand, RefundResponse>
{
    public async Task<Result<RefundResponse>> Handle(ApproveRefundRequestCommand request, CancellationToken cancellationToken)
    {
        OrderRefund? asked = await refundRepository.GetAsync(request.RefundId, cancellationToken);
        if (asked is null || asked.OrganizationId != request.OrganizationId)
        {
            return Result.Failure<RefundResponse>(OrderRefundErrors.NotFound);
        }

        await using DbTransaction transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        RefundableOrder current = (await refunder.LockAsync(asked.OrderId, cancellationToken))!;
        if (current.OpenRequest is not { } open || open.Id != request.RefundId)
        {
            return Result.Failure<RefundResponse>(OrderRefundErrors.AlreadyAnswered);
        }

        // Some of the tickets may have been refunded another way since: the rest is what can still be given back.
        Guid[] stillValid = [.. open.Tickets.Select(t => t.TicketId).Where(id => current.ValidTickets.Any(t => t.Id == id))];
        Result<IReadOnlyList<Ticket>> selected = RefundSelection.Pick(current, stillValid);
        if (selected.IsFailure)
        {
            return Result.Failure<RefundResponse>(selected.Error);
        }

        Result<OrderRefund> refund = await refunder.GiveBackAsync(
            current, selected.Value, OrderRefundOrigin.Buyer, request.ActorId, request.Note, open, cancellationToken);
        if (refund.IsFailure)
        {
            return Result.Failure<RefundResponse>(refund.Error);
        }

        await refunder.CommitAsync(transaction, cancellationToken);
        _ = await refunder.HandOverAsync(refund.Value, cancellationToken);

        return new RefundResponse(refund.Value.Id, refund.Value.Status.ToString(), refund.Value.Amount, refund.Value.Currency);
    }
}

internal sealed class DeclineRefundRequestCommandHandler(
    OrderRefunder refunder,
    IOrderRefundRepository refundRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<DeclineRefundRequestCommand>
{
    public async Task<Result> Handle(DeclineRefundRequestCommand request, CancellationToken cancellationToken)
    {
        OrderRefund? asked = await refundRepository.GetAsync(request.RefundId, cancellationToken);
        if (asked is null || asked.OrganizationId != request.OrganizationId)
        {
            return Result.Failure(OrderRefundErrors.NotFound);
        }

        await using DbTransaction transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        RefundableOrder current = (await refunder.LockAsync(asked.OrderId, cancellationToken))!;
        if (current.OpenRequest is not { } open || open.Id != request.RefundId)
        {
            return Result.Failure(OrderRefundErrors.AlreadyAnswered);
        }

        Result declined = open.Decline(request.ActorId, request.Note, dateTimeProvider.UtcNow);
        if (declined.IsFailure)
        {
            return declined;
        }

        await refunder.CommitAsync(transaction, cancellationToken);

        return Result.Success();
    }
}
