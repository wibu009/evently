using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Modules.Users.IntegrationEvents.Users;
using MassTransit;

namespace Evently.Modules.Users.Presentation.Users;

public sealed class GetUserPermissionsRequestConsumer(IPermissionService permissionService)
    : IConsumer<GetUserPermissionsRequest>
{
    public async Task Consume(ConsumeContext<GetUserPermissionsRequest> context)
    {
        Result<PermissionsResponse> result =
            await permissionService.GetUserPermissionsAsync(new IdentityClaims(
                context.Message.IdentityId, context.Message.Email, context.Message.FirstName, context.Message.LastName));

        if (result.IsSuccess)
        {
            await context.RespondAsync(result.Value);
        }
        else
        {
            await context.RespondAsync(result.Error);
        }
    }
}
