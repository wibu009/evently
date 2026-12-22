using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Ticketing.Application.Revenue.GetPlatformRevenue;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Ticketing.Presentation.Revenue;

internal sealed class GetPlatformRevenueEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("console/revenue", async (int? year, ISender sender) =>
            {
                Result<IReadOnlyList<PlatformRevenueResponse>> result = await sender.Send(new GetPlatformRevenueQuery(year ?? DateTime.UtcNow.Year));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .WithTags("Console")
            .WithName("Get Platform Revenue")
            .WithSummary("Platform fees earned per organization (Evently staff)");
    }
}
