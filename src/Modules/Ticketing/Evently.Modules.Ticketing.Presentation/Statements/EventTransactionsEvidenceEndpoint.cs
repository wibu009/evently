using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Ticketing.Application.Statements;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Ticketing.Presentation.Statements;

internal sealed class GetEventTransactionsEvidenceEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("console/events/{id:guid}/transactions-evidence", async (Guid id, ISender sender) =>
            {
                Result<EventTransactionsEvidenceResponse> result = await sender.Send(
                    new GetEventTransactionsEvidenceQuery(id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .WithTags("Console")
            .WithName("Get Event Transactions Evidence")
            .WithSummary("Exports order and gateway transaction references for compliance evidence bundles");
    }
}
