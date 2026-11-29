namespace Evently.Modules.Users.IntegrationEvents.Users;

public sealed record GetUserPermissionsRequest(string IdentityId, string? Email = null, string? FirstName = null, string? LastName = null);
