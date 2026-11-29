using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Users.Domain.Users;

namespace Evently.Modules.Users.Application.Users.GetUserIdByEmail;

internal sealed class GetUserIdByEmailQueryHandler(IDbConnectionFactory dbConnectionFactory) : IQueryHandler<GetUserIdByEmailQuery, Guid>
{
    public async Task<Result<Guid>> Handle(GetUserIdByEmailQuery request, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        Guid? id = await connection.QuerySingleOrDefaultAsync<Guid?>(
            new CommandDefinition("SELECT id FROM users.users WHERE lower(email) = lower(@Email)", request, cancellationToken: cancellationToken));

        return id is { } userId ? userId : Result.Failure<Guid>(UserErrors.NotFoundByEmail(request.Email));
    }
}
