using Evently.Common.Application.Messaging;

namespace Evently.Modules.Organizations.Application.Organizations.CreateOrganization;

/// <summary>Self-serve onboarding: anyone signed in to Studio can open an organization and becomes its owner.</summary>
public sealed record CreateOrganizationCommand(Guid ActorId, string ActorEmail, string Name, string Slug) : ICommand<Guid>;
