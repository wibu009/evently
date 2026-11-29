using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Ticketing.Application.Revenue.GetOrganizationOrders;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Ticketing.Presentation.Revenue;

internal sealed class GetOrganizationOrdersEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("organizations/{id:guid}/orders", async (Guid id, Guid? eventId, string? cursor, int? limit, ICurrentActor actor, ISender sender) =>
            {
                Result<OrganizationOrdersPage> result = await sender.Send(
                    new GetOrganizationOrdersQuery(actor.Id, id, eventId, cursor, limit ?? 25));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags("Revenue")
            .WithName("Get Organization Orders")
            .WithSummary("The organization's orders, newest first, cursor-paginated (owners, managers, finance)");
    }
}
