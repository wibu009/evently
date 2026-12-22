using Evently.Common.Application.Auditing;
using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Organizations.Application.Organizations.GetAuditLog;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Organizations.Presentation.Organizations;

internal sealed class GetOrganizationOrgAuditLogEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("organizations/{id:guid}/org-audit-log", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result<IReadOnlyList<AuditEntryResponse>> result =
                    await sender.Send(new GetOrganizationOrgAuditLogQuery(actor.Id, id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Get Organization Org Audit Log")
            .WithSummary("Membership, status, appearance and seller changes made in the organization (owners)");
    }
}
