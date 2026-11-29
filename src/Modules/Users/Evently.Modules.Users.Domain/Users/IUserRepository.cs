namespace Evently.Modules.Users.Domain.Users;

public interface IUserRepository
{
    Task<User?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailWithRolesAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> ExistsByIdentityAsync(string identityId, CancellationToken cancellationToken = default);
    void Insert(User user);
    void AttachRole(Role role);
}
