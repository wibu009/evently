using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Users.Application.Abstractions.Identity;
using Evently.Modules.Users.Domain.Users;

namespace Evently.Modules.Users.Application.Users.SecureAccount;

/// <summary>"Somebody is in my account": the owner throws everybody out, themselves included.</summary>
public sealed record SecureAccountCommand(Guid UserId) : ICommand<SecureAccountResponse>;

/// <param name="EmailSent">False: the link could not be sent, "Forgot password" on the sign-in page does the same.</param>
public sealed record SecureAccountResponse(bool EmailSent);

internal sealed class SecureAccountCommandHandler(IUserRepository userRepository, IIdentityProviderService identityProviderService)
    : ICommandHandler<SecureAccountCommand, SecureAccountResponse>
{
    public async Task<Result<SecureAccountResponse>> Handle(SecureAccountCommand request, CancellationToken cancellationToken)
    {
        User? user = await userRepository.GetAsync(request.UserId, cancellationToken);
        if (user is null)
        {
            return Result.Failure<SecureAccountResponse>(UserErrors.NotFound(request.UserId));
        }

        Result<bool> secured = await identityProviderService.SecureAccountAsync(user.IdentityId, cancellationToken);

        return secured.IsSuccess
            ? new SecureAccountResponse(secured.Value)
            : Result.Failure<SecureAccountResponse>(secured.Error);
    }
}
