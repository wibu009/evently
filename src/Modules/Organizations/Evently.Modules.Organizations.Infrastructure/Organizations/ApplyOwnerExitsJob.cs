using Evently.Common.Application.Clock;
using Evently.Modules.Organizations.Application.Abstractions.Data;
using Evently.Modules.Organizations.Domain.Organizations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Quartz;

namespace Evently.Modules.Organizations.Infrastructure.Organizations;

/// <summary>Removes or demotes the owners whose waiting period ended without anybody cancelling it.</summary>
[DisallowConcurrentExecution]
internal sealed class ApplyOwnerExitsJob(
    IServiceScopeFactory serviceScopeFactory,
    IDateTimeProvider dateTimeProvider,
    ILogger<ApplyOwnerExitsJob> logger) : IJob
{
    internal const int IntervalInSeconds = 60;
    private const int BatchSize = 100;

    public async Task Execute(IJobExecutionContext context)
    {
        using IServiceScope scope = serviceScopeFactory.CreateScope();
        IOrganizationRepository repository = scope.ServiceProvider.GetRequiredService<IOrganizationRepository>();
        IUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        DateTime utcNow = dateTimeProvider.UtcNow;
        IReadOnlyList<Organization> organizations = await repository.GetWithDueOwnerExitsAsync(utcNow, BatchSize, context.CancellationToken);
        if (organizations.Count == 0)
        {
            return;
        }

        foreach (Organization organization in organizations)
        {
            organization.ApplyDueOwnerExits(utcNow);
        }

        await unitOfWork.SaveChangesAsync(context.CancellationToken);

        logger.LogInformation("Organizations - owner changes applied in {Count} organization(s)", organizations.Count);
    }
}

internal sealed class ConfigureApplyOwnerExitsJob : IConfigureOptions<QuartzOptions>
{
    public void Configure(QuartzOptions options)
    {
        string jobName = typeof(ApplyOwnerExitsJob).FullName!;

        options
            .AddJob<ApplyOwnerExitsJob>(configure => configure.WithIdentity(jobName))
            .AddTrigger(configure => configure
                .ForJob(jobName)
                .WithSimpleSchedule(schedule => schedule.WithIntervalInSeconds(ApplyOwnerExitsJob.IntervalInSeconds).RepeatForever()));
    }
}
