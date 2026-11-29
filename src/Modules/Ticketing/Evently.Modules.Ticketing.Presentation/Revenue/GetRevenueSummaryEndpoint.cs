using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Ticketing.Application.Revenue.GetRevenueSummary;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Ticketing.Presentation.Revenue;

internal sealed class GetRevenueSummaryEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("organizations/{id:guid}/revenue", async (Guid id, int? year, ICurrentActor actor, ISender sender) =>
            {
                Result<RevenueSummaryResponse> result = await sender.Send(
                    new GetRevenueSummaryQuery(actor.Id, id, year ?? DateTime.UtcNow.Year));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags("Revenue")
            .WithName("Get Revenue Summary")
            .WithSummary("Gross, platform fee and net revenue per currency, event and day (owners, managers, finance)");
    }
}
