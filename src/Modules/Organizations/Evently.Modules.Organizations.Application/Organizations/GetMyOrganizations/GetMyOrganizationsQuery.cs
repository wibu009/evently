using Evently.Common.Application.Messaging;

namespace Evently.Modules.Organizations.Application.Organizations.GetMyOrganizations;

public sealed record GetMyOrganizationsQuery(Guid ActorId) : IQuery<IReadOnlyList<MyOrganizationResponse>>;

public sealed record MyOrganizationResponse(Guid Id, string Name, string Slug, string Status, string Role);
