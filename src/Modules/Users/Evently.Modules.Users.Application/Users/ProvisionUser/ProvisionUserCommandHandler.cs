using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Users.Application.Abstractions.Data;
using Evently.Modules.Users.Domain.Users;

namespace Evently.Modules.Users.Application.Users.ProvisionUser;

internal sealed class ProvisionUserCommandHandler(IUserRepository userRepository, IUnitOfWork unitOfWork)
    : ICommandHandler<ProvisionUserCommand>
{
    public async Task<Result> Handle(ProvisionUserCommand request, CancellationToken cancellationToken)
    {
        if (await userRepository.ExistsByIdentityAsync(request.IdentityId, cancellationToken))
        {
            return Result.Success();
        }

        string email = request.Email.Trim().ToLowerInvariant();

        // An email already bound to another identity is never re-bound silently.
        if (await userRepository.GetByEmailWithRolesAsync(email, cancellationToken) is not null)
        {
            return Result.Failure(UserErrors.EmailAlreadyBound);
        }

        var user = User.Create(
            email,
            string.IsNullOrWhiteSpace(request.FirstName) ? email.Split('@')[0] : request.FirstName.Trim(),
            request.LastName.Trim(),
            request.IdentityId);

        userRepository.Insert(user);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
#pragma warning disable CA1031 // Unique-key violation from a concurrent first request is resolved by re-reading.
        catch (Exception)
#pragma warning restore CA1031
        {
            // Two first requests raced: fine when the other one created the account.
            if (!await userRepository.ExistsByIdentityAsync(request.IdentityId, CancellationToken.None))
            {
                throw;
            }
        }

        return Result.Success();
    }
}
