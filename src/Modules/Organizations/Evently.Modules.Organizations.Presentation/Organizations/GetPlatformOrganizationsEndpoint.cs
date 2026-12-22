using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Organizations.Application.Organizations.GetPlatformOrganizations;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Organizations.Presentation.Organizations;

internal sealed class GetPlatformOrganizationsEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("console/organizations", async (ISender sender, string? status, string? search) =>
            {
                Result<IReadOnlyList<PlatformOrganizationResponse>> result =
                    await sender.Send(new GetPlatformOrganizationsQuery(status, search));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .WithTags(Tags.Console)
            .WithName("Get Platform Organizations")
            .WithSummary("Lists all organizations on the platform for Evently staff");
    }
}
