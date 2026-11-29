using Evently.Common.Application.Messaging;

namespace Evently.Modules.Users.Application.Users.GetUserIdByEmail;

/// <summary>Internal lookup (seeding, operator tooling). Never exposed to customers.</summary>
public sealed record GetUserIdByEmailQuery(string Email) : IQuery<Guid>;
