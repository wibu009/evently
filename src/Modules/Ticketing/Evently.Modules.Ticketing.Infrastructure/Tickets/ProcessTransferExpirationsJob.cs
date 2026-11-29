using Evently.Common.Application.Clock;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Tickets.Transfers;
using Evently.Modules.Ticketing.Domain.Tickets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Quartz;

namespace Evently.Modules.Ticketing.Infrastructure.Tickets;

/// <summary>Closes offers nobody accepted in time (the holder is told the ticket is still theirs).</summary>
[DisallowConcurrentExecution]
internal sealed class ProcessTransferExpirationsJob(
    IServiceScopeFactory serviceScopeFactory,
    IDateTimeProvider dateTimeProvider,
    ILogger<ProcessTransferExpirationsJob> logger) : IJob
{
    public async Task Execute(IJobExecutionContext context)
    {
        using IServiceScope scope = serviceScopeFactory.CreateScope();
        ITicketTransferRepository repository = scope.ServiceProvider.GetRequiredService<ITicketTransferRepository>();
        IUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        DateTime utcNow = dateTimeProvider.UtcNow;
        IReadOnlyList<TicketTransfer> expired = await repository.GetExpiredPendingAsync(utcNow, 200, context.CancellationToken);
        if (expired.Count == 0)
        {
            return;
        }

        foreach (TicketTransfer transfer in expired)
        {
            transfer.Expire(utcNow);
        }

        await unitOfWork.SaveChangesAsync(context.CancellationToken);

        logger.LogInformation("Ticketing - {Count} ticket transfer offer(s) expired", expired.Count);
    }
}

internal sealed class ConfigureProcessTransferExpirationsJob(IOptions<TransferOptions> transferOptions) : IConfigureOptions<QuartzOptions>
{
    public void Configure(QuartzOptions options)
    {
        string jobName = typeof(ProcessTransferExpirationsJob).FullName!;

        options
            .AddJob<ProcessTransferExpirationsJob>(configure => configure.WithIdentity(jobName))
            .AddTrigger(configure => configure
                .ForJob(jobName)
                .WithSimpleSchedule(schedule => schedule.WithIntervalInSeconds(transferOptions.Value.ExpirationIntervalInSeconds).RepeatForever()));
    }
}
