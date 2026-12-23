using Evently.Common.Application.Clock;
using Evently.Modules.Payments.Application.Payments.ExecuteRefund;
using Evently.Modules.Payments.Domain.Payments;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Quartz;

namespace Evently.Modules.Payments.Infrastructure.Payments;

public sealed class RefundsOptions
{
    /// <summary>How often refunds waiting for a retry, and sellers waiting for a reminder, are looked for.</summary>
    public int IntervalInSeconds { get; init; } = 60;
}

[DisallowConcurrentExecution]
internal sealed class ProcessDueRefundsJob(
    IServiceScopeFactory serviceScopeFactory,
    IDateTimeProvider dateTimeProvider,
    ILogger<ProcessDueRefundsJob> logger) : IJob
{
    private const int BatchSize = 50;

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<PaymentRefund> due;
        using (IServiceScope scope = serviceScopeFactory.CreateScope())
        {
            due = await scope.ServiceProvider
                .GetRequiredService<IPaymentRefundRepository>()
                .GetDueAsync(dateTimeProvider.UtcNow, BatchSize, cancellationToken);
        }

        foreach (PaymentRefund refund in due)
        {
            // A scope of its own: one refund that keeps failing must not hold up the others.
            using IServiceScope scope = serviceScopeFactory.CreateScope();
            try
            {
                await scope.ServiceProvider.GetRequiredService<ISender>().Send(new ProcessDueRefundCommand(refund.Id), cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Payments - refund {RefundId} could not be processed", refund.Id);
            }
        }
    }
}
