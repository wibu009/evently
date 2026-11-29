using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Attendance.Application.Abstractions.Organizations;

namespace Evently.Modules.Attendance.Application.EventStatistics.GetEventStatistics;

public sealed record GetEventStatisticsQuery(Guid ActorId, Guid EventId) : IQuery<EventStatistics>, IEventScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.View;
}
