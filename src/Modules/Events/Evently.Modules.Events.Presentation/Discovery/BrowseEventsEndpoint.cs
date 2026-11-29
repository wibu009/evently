using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Discovery.BrowseEvents;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Discovery;

internal sealed class BrowseEventsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("events/browse", async (
                ISender sender,
                string? search,
                Guid? categoryId,
                string? organizer,
                DateTime? from,
                DateTime? to,
                bool? deals,
                string? sort,
                string? cursor,
                int limit = 24) =>
            {
                BrowseSort order = string.Equals(sort, "newest", StringComparison.OrdinalIgnoreCase) ? BrowseSort.Newest : BrowseSort.Soonest;

                Result<BrowseEventsPage> result = await sender.Send(
                    new BrowseEventsQuery(search, categoryId, organizer, from, to, deals ?? false, order, cursor, limit));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .AllowAnonymous()
            .WithTags(Tags.Discovery)
            .WithName("Browse Events")
            .WithSummary("Search and filter published events with cursor pagination (infinite scroll)");
    }
}
