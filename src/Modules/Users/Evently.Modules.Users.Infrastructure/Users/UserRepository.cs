using Evently.Modules.Users.Domain.Users;
using Evently.Modules.Users.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Users.Infrastructure.Users;

internal sealed class UserRepository(UsersDbContext context) : IUserRepository
{
    public async Task<User?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Users.SingleOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public async Task<User?> GetByEmailWithRolesAsync(string email, CancellationToken cancellationToken = default)
    {
        return await context.Users
            .Include(u => u.Roles)
            .SingleOrDefaultAsync(u => u.Email == email, cancellationToken);
    }

    public void AttachRole(Role role)
    {
        if (context.Entry(role).State == EntityState.Detached)
        {
            context.Attach(role);
        }
    }

    public Task<bool> ExistsByIdentityAsync(string identityId, CancellationToken cancellationToken = default) =>
        context.Users.AnyAsync(u => u.IdentityId == identityId, cancellationToken);

    public void Insert(User user)
    {
        foreach (Role role in user.Roles)
        {
            context.Attach(role);
        }
        
        context.Users.Add(user);
    }
}
