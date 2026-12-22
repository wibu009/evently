using Evently.Common.Application.Authorization;
using Evently.Common.Application.Privacy;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Users.Application.Users.GetUser;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Users.Presentation.Users;

internal sealed class GetUserProfileEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("console/users/{id:guid}/profile", async (Guid id, ISender sender) => 
            { 
                Result<UserResponse> result = await sender.Send(new GetUserQuery(id));
                return result.Match(
                    user => Results.Ok(user with
                    {
                        Email = PersonalDataMask.Email(user.Email) ?? string.Empty,
                        FirstName = PersonalDataMask.Text(user.FirstName) ?? string.Empty,
                        LastName = PersonalDataMask.Text(user.LastName) ?? string.Empty
                    }),
                    ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .WithTags(Tags.Users)
            .WithName("Get User Profile")
            .Produces<UserResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithSummary("A user's profile with the personal data masked (Evently staff)")
            .WithDescription("Fetches the profile details (e.g., email, first name, last name) of a user identified by their unique GUID.");
    }
}

internal sealed class RevealUserProfileEndpoint : IConsoleEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("console/users/{id:guid}/profile/reveal", async (Guid id, ISender sender) =>
            {
                Result<UserResponse> result = await sender.Send(new GetUserQuery(id));
                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.PlatformAdmin)
            .RequirePersonalDataAccess(PersonalDataAccessKind.Reveal, "user-profile", "id")
            .WithTags(Tags.Users)
            .WithName("Reveal User Profile")
            .Produces<UserResponse>()
            .WithSummary("A user's email and name in full; needs a reason and is logged (Evently staff)");
    }
}
