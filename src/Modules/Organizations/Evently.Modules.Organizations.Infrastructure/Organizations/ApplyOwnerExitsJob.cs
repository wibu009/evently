using Evently.Common.Application.Clock;
using Evently.Modules.Organizations.Application.Abstractions.Data;
using Evently.Modules.Organizations.Domain.Organizations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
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

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        using IServiceScope scope = serviceScopeFactory.CreateScope();
        IOrganizationRepository repository = scope.ServiceProvider.GetRequiredService<IOrganizationRepository>();
        IUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        DateTime utcNow = dateTimeProvider.UtcNow;
        IReadOnlyList<Organization> organizations = await repository.GetWithDueOwnerExitsAsync(utcNow, BatchSize, cancellationToken);
        if (organizations.Count == 0)
        {
            return;
        }

        foreach (Organization organization in organizations)
        {
            organization.ApplyDueOwnerExits(utcNow);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Organizations - owner changes applied in {Count} organization(s)", organizations.Count);
    }
}
