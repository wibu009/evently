namespace Evently.Modules.Users.Domain.Users;

public sealed class Role
{
    public static readonly Role Administrator = new("Administrator");
    public static readonly Role Member = new("Member");
    
    public Role(string name) => Name = name;

    /// <summary>The well-known role with this name, or null.</summary>
    public static Role? FromName(string name) =>
        new[] { Administrator, Member }.FirstOrDefault(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase));
    
    private Role() { } 
    
    public string Name { get; private set; }
}
