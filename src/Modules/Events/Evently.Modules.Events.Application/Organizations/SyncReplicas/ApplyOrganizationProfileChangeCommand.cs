#pragma warning disable CA1054 // Organization URLs are transported as validated strings by design.

using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Design;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Organizations.SyncReplicas;

public sealed record ApplyOrganizationProfileChangeCommand(
    Guid OrganizationId,
    string Name,
    string Slug,
    string? Description,
    OrganizationStatus Status,
    DateTime? VerificationRequestedAtUtc,
    EventPageLayout Layout,
    EventTypeface Typeface,
    EventTexture Texture,
    EventSurfaceStyle SurfaceStyle,
    EventCornerStyle CornerStyle,
    EventOrnamentStyle OrnamentStyle,
    EventHeadlineStyle HeadlineStyle,
    OrganizationEventListStyle EventListStyle,
    string? AccentColor,
    string? BackgroundColor,
    string? ForegroundColor,
    string? DarkAccentColor,
    string? DarkBackgroundColor,
    string? DarkForegroundColor,
    string? Tagline,
    string? HeroBannerUrl,
    string? LogoUrl,
    string? WebsiteUrl,
    string? Location,
    DateTime ChangedAtUtc) : ICommand;

internal sealed class ApplyOrganizationProfileChangeCommandHandler(IOrganizationReplicaStore replicaStore)
    : ICommandHandler<ApplyOrganizationProfileChangeCommand>
{
    public async Task<Result> Handle(ApplyOrganizationProfileChangeCommand request, CancellationToken cancellationToken)
    {
        await replicaStore.UpsertProfileAsync(
            request.OrganizationId,
            request.Name,
            request.Slug,
            request.Description,
            request.Status,
            request.VerificationRequestedAtUtc,
            request.Layout,
            request.Typeface,
            request.Texture,
            request.SurfaceStyle,
            request.CornerStyle,
            request.OrnamentStyle,
            request.HeadlineStyle,
            request.EventListStyle,
            request.AccentColor,
            request.BackgroundColor,
            request.ForegroundColor,
            request.DarkAccentColor,
            request.DarkBackgroundColor,
            request.DarkForegroundColor,
            request.Tagline,
            request.HeroBannerUrl,
            request.LogoUrl,
            request.WebsiteUrl,
            request.Location,
            request.ChangedAtUtc,
            cancellationToken);

        return Result.Success();
    }
}
