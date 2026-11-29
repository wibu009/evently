namespace Evently.Common.Domain.Organizations;

/// <summary>The caller's role in the organization owning a resource.</summary>
public sealed record OrganizationRoleGrant(Guid OrganizationId, OrganizationRole Role);
