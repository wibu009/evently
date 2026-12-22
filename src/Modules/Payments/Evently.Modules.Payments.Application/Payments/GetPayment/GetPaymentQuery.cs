using Evently.Common.Application.Messaging;

namespace Evently.Modules.Payments.Application.Payments.GetPayment;

public sealed record GetPaymentQuery(Guid PaymentId, Guid? CustomerId = null) : IQuery<PaymentResponse>;
