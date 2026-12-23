using System.Text.Json;
using Evently.Common.Application.Clock;
using Evently.Modules.Events.Application.Abstractions.Events;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.TicketTypes;
using Evently.Modules.Events.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Events.Infrastructure.Events;

internal sealed class EventRevisionRecorder(
    IEventRevisionRepository revisionRepository,
    EventsDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IEventRevisionRecorder
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task RecordAsync(
        Event @event,
        string action,
        Guid actorId,
        string? clientIp = null,
        CancellationToken cancellationToken = default)
    {
        int nextRevision = await revisionRepository.GetNextRevisionNumberAsync(@event.Id, cancellationToken);
        List<TicketType> ticketTypes = await dbContext.TicketTypes
            .AsNoTracking()
            .Where(t => t.EventId == @event.Id)
            .ToListAsync(cancellationToken);

        string snapshotJson = JsonSerializer.Serialize(
            new
            {
                @event.Id,
                @event.OrganizationId,
                @event.CategoryId,
                @event.Title,
                @event.Description,
                @event.Location,
                @event.StartAtUtc,
                @event.EndAtUtc,
                @event.Currency,
                Status = @event.Status.ToString(),
                @event.LegalHold,
                @event.TakedownReasonCode,
                @event.TakedownPublicNotice,
                @event.TakedownLegalBasisRef,
                @event.VenueName,
                @event.Latitude,
                @event.Longitude,
                @event.VenueMapUrl,
                Layout = @event.Layout.ToString(),
                Typeface = @event.Typeface.ToString(),
                Texture = @event.Texture.ToString(),
                SurfaceStyle = @event.SurfaceStyle.ToString(),
                CornerStyle = @event.CornerStyle.ToString(),
                OrnamentStyle = @event.OrnamentStyle.ToString(),
                HeadlineStyle = @event.HeadlineStyle.ToString(),
                @event.AccentColor,
                @event.BackgroundColor,
                @event.ForegroundColor,
                @event.DarkAccentColor,
                @event.DarkBackgroundColor,
                @event.DarkForegroundColor,
                @event.Tagline,
                @event.HeroBannerUrl,
                Images = @event.Images.Select(i => new { i.Id, i.ImageUrl, Kind = i.Kind.ToString(), i.IsCover, i.Caption }),
                ContentBlocks = @event.ContentBlocks.Select(b => new
                {
                    Kind = b.Kind.ToString(),
                    b.IsVisible,
                    b.Heading,
                    b.Body,
                    b.Items
                }),
                TicketTypes = ticketTypes.Select(t => new { t.Id, t.Name, t.Price, t.Currency, t.Quantity, t.MaxPerOrder, t.Zone })
            },
            Json);

        var revision = EventRevision.Capture(
            @event.Id,
            @event.OrganizationId,
            nextRevision,
            action,
            actorId,
            clientIp,
            dateTimeProvider.UtcNow,
            snapshotJson);

        revisionRepository.Insert(revision);
    }
}
