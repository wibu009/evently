using Evently.Common.Application.Clock;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Domain.Tickets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Quartz;

namespace Evently.Modules.Ticketing.Infrastructure.Tickets;

/// <summary>Closes offers nobody accepted in time (the holder is told the ticket is still theirs).</summary>
[DisallowConcurrentExecution]
internal sealed class ProcessTransferExpirationsJob(
    IServiceScopeFactory serviceScopeFactory,
    IDateTimeProvider dateTimeProvider,
    ILogger<ProcessTransferExpirationsJob> logger) : IJob
{
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        using IServiceScope scope = serviceScopeFactory.CreateScope();
        ITicketTransferRepository repository = scope.ServiceProvider.GetRequiredService<ITicketTransferRepository>();
        IUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        DateTime utcNow = dateTimeProvider.UtcNow;
        IReadOnlyList<TicketTransfer> expired = await repository.GetExpiredPendingAsync(utcNow, 200, cancellationToken);
        if (expired.Count == 0)
        {
            return;
        }

        foreach (TicketTransfer transfer in expired)
        {
            transfer.Expire(utcNow);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Ticketing - {Count} ticket transfer offer(s) expired", expired.Count);
    }
}
