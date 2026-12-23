using Microsoft.Extensions.DependencyInjection;
using Quartz;

namespace Evently.Common.Infrastructure.Scheduling;

public static class RecurringJobExtensions
{
    /// <summary>
    /// Runs <typeparamref name="TJob"/> again and again, in the hosts that start the scheduler (see AddInfrastructure: the
    /// Console does not). The interval is read when the scheduler is built, after every options source has been applied.
    /// </summary>
    public static IServiceCollection AddRecurringJob<TJob>(this IServiceCollection services, Func<IServiceProvider, int> intervalInSeconds)
        where TJob : class, IJob
    {
        string jobName = typeof(TJob).FullName!;

        services.AddQuartz(quartz =>
        {
            quartz.AddJob<TJob>(job => job.WithIdentity(jobName));
            quartz.AddTrigger((provider, trigger) => trigger
                .ForJob(jobName)
                .WithSimpleSchedule(schedule => schedule
                    .WithInterval(TimeSpan.FromSeconds(intervalInSeconds(provider)))
                    .RepeatForever()));
        });

        return services;
    }
}
