using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Console.GetOrganizations;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Console;

internal sealed class GetPlatformOrganizationsEndpoint : IEndpoint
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
            .WithSummary("All organizations with their status and activity (Evently staff)");
    }
}
