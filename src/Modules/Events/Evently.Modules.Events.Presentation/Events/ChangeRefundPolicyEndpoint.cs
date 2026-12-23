using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Domain.Refunds;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Events.Application.Events.ChangeRefundPolicy;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Events.Presentation.Events;

internal sealed class ChangeRefundPolicyEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("events/{id:guid}/refund-policy", async (Guid id, Request request, ICurrentActor actor, ISender sender) =>
            {
                if (!Enum.TryParse(request.RefundPolicy, ignoreCase: false, out RefundPolicy refundPolicy) || !Enum.IsDefined(refundPolicy))
                {
                    return Results.Problem(
                        statusCode: StatusCodes.Status400BadRequest,
                        title: "Events.UnknownRefundPolicy",
                        detail: "Unknown refund policy");
                }

                Result result = await sender.Send(new ChangeRefundPolicyCommand(actor.Id, id, refundPolicy));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Organizer)
            .WithTags(Tags.Events)
            .WithName("Change Refund Policy")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .WithSummary("Sets until when buyers may refund their own tickets; a published event can only become more generous");
    }

    internal sealed record Request(string RefundPolicy);
}
