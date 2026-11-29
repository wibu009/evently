using Evently.Common.Application.Messaging;

namespace Evently.Modules.Events.Application.Discovery.GetOrganizer;

/// <summary>Public organizer page: profile and what they have on sale.</summary>
public sealed record GetOrganizerQuery(string Slug) : IQuery<OrganizerResponse>;

public sealed record OrganizerResponse(Guid Id, string Name, string Slug, string? Description, bool Verified, int UpcomingEvents, decimal TicketsSold);
