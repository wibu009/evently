using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Organizations.Application.Organizations.GetOrganization;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Organizations.Presentation.Organizations;

internal sealed class GetOrganizationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("organizations/{id:guid}", async (Guid id, ICurrentActor actor, ISender sender) =>
            {
                Result<OrganizationResponse> result = await sender.Send(new GetOrganizationQuery(actor.Id, id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Organizations)
            .WithName("Get Organization")
            .WithSummary("Gets organization details, members, appearance, and caller capabilities");
    }
}
