using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Common.Security;
using Evently.Modules.Users.Application.Users.SecureAccount;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Users.Presentation.Users;

/// <summary>
/// No second factor is asked for: the owner is in a hurry, and a thief who presses the button only throws themselves out (the
/// new-password link goes to the mailbox of the account).
/// </summary>
internal sealed class SecureAccountEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("users/my-profile/secure", async (ICurrentActor actor, ISender sender) =>
            {
                Result<SecureAccountResponse> result = await sender.Send(new SecureAccountCommand(actor.Id));

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .RequireAuthorization(AppPolicies.Customer)
            .RequireRateLimiting(RateLimitPolicies.Sensitive)
            .WithTags(Tags.Users)
            .WithName("Secure My Account")
            .Produces<SecureAccountResponse>()
            .WithSummary("Signs the caller out everywhere, voids the password and emails a link for a new one")
            .WithDescription("Takes no input: the account is the one in the access token.");
    }
}
