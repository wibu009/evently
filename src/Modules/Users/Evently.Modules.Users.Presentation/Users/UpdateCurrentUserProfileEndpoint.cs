using Evently.Common.Application.Authentication;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Users.Application.Users.UpdateUser;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Users.Presentation.Users;

internal sealed class UpdateCurrentUserProfileEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("users/my-profile", async (Request request, ICurrentActor actor, ISender sender) =>
            {
                Result result = await sender.Send(new UpdateUserCommand(actor.Id, request.FirstName, request.LastName));

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .RequireAuthorization(Permissions.ModifyUser)
            .WithTags(Tags.Users)
            .WithName("Update Current User Profile")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .WithSummary("Updates the caller's own profile")
            .WithDescription("Updates the first and last name of the signed-in user. The user is taken from the access token, never from the request.");
    }

    private sealed record Request(string FirstName, string LastName);
}
