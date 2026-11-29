using Evently.Common.Domain;

namespace Evently.Modules.Users.Domain.Users;

public sealed class User : Entity
{
    private readonly List<Role> _roles = [];
    
    private User() { }
    
    public Guid Id { get; private set; }
    public string Email { get; private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public string IdentityId { get; private set; }
    public IReadOnlyCollection<Role> Roles => [.. _roles];

    public static User Create(string email, string firstName, string lastName, string identityId)
    {
        var user = new User
        {
            Id = Guid.CreateVersion7(),
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            IdentityId = identityId
        };
        
        user._roles.Add(Role.Member);

        user.RaiseDomainEvent(new UserRegisteredDomainEvent(user.Id));
        
        return user;
    }

    /// <summary>Adds a role. Returns false when the user already had it.</summary>
    public bool GrantRole(Role role)
    {
        if (_roles.Exists(r => r.Name == role.Name))
        {
            return false;
        }

        _roles.Add(role);
        RaiseDomainEvent(new UserRoleGrantedDomainEvent(Id, role.Name));

        return true;
    }

    public void Update(string firstName, string lastName)
    {
        if (FirstName == firstName && LastName == lastName)
        {
            return;
        }
        
        FirstName = firstName;
        LastName = lastName;

        RaiseDomainEvent(new UserProfileUpdatedDomainEvent(Id, FirstName, LastName));
    }
}
