using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Payments.Application.Abstractions.Organizations;

namespace Evently.Modules.Payments.Application.Payments.RefundPayment;

/// <summary>An organizer's finance team refunds (part of) a payment for one of its own orders.</summary>
public sealed record RefundPaymentCommand(Guid ActorId, Guid PaymentId, decimal? Amount) : ICommand, IPaymentScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageFinance;
}
