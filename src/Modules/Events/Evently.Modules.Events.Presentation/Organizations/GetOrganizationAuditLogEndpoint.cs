using Evently.Common.Application.Auditing;
using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Organizations.GetAuditLog;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Organizations;

internal sealed class GetOrganizationAuditLogEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("organizations/{id:guid}/audit-log", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result<IReadOnlyList<AuditEntryResponse>> result = await sender.Send(new GetOrganizationAuditLogQuery(actor.Id, id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Get Organization Audit Log")
            .WithSummary("Event, tier and team changes made in the organization (owners)");
    }
}
