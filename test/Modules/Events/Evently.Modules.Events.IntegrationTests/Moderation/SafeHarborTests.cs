using Evently.Common.Domain;
using Evently.Modules.Events.Application.Events.CreateEvent;
using Evently.Modules.Events.Application.Events.PublishEvent;
using Evently.Modules.Events.Application.Events.UpdateEvent;
using Evently.Modules.Events.Application.Moderation;
using Evently.Modules.Events.Application.TicketTypes.CreateTicketType;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.Moderation;
using Evently.Modules.Events.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Evently.Modules.Events.IntegrationTests.Moderation;

public class SafeHarborTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly PublishAttestationInput ValidAttestation = new(
        EventPublishAttestationPolicy.CurrentVersion,
        EventPublishAttestationPolicy.TextSha256,
        "PERMIT-VN-2026-009",
        "203.0.113.10",
        "Evently.IntegrationTests/1.0");

    [Fact]
    public async Task PublishWithAttestation_AndUpdate_ShouldRecordAppendOnlyRevisions()
    {
        await CleanDatabaseAsync();
        Guid orgId = await Sender.CreateOrganizationAsync();
        Guid categoryId = await Sender.CreateCategoryAsync("Music");
        Guid eventId = await Sender.CreateEventAsync(categoryId, DateTime.UtcNow.AddDays(10), orgId);
        (await Sender.Send(new CreateTicketTypeCommand(CommandHelpers.ActorId, eventId, "GA", 20m, "USD", 50m))).IsSuccess.Should().BeTrue();

        (await Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, eventId, ValidAttestation, "203.0.113.10"))).IsSuccess.Should().BeTrue();
        (await Sender.Send(new UpdateEventCommand(CommandHelpers.ActorId, eventId, "Updated Acoustic Night", "Updated desc", "Hall B"))).IsSuccess.Should().BeTrue();

        List<EventRevision> revisions = await DbContext.Set<EventRevision>()
            .AsNoTracking()
            .Where(r => r.EventId == eventId)
            .OrderBy(r => r.RevisionNumber)
            .ToListAsync();

        revisions.Should().HaveCount(2);
        revisions[0].Action.Should().Be("Published");
        revisions[1].Action.Should().Be("UpdatedDetails");

        Func<Task> tamperRevision = () => DbContext.Database.ExecuteSqlRawAsync(
            "UPDATE events.event_revisions SET action = 'Forged' WHERE event_id = {0}", eventId);
        await tamperRevision.Should().ThrowAsync<PostgresException>();

        Func<Task> tamperAttestation = () => DbContext.Database.ExecuteSqlRawAsync(
            "UPDATE events.event_publish_attestations SET permit_reference = 'NONE' WHERE event_id = {0}", eventId);
        await tamperAttestation.Should().ThrowAsync<PostgresException>();
    }

    [Fact]
    public async Task Screener_ShouldRejectProhibitedListing_AndFlagHighValueUnverifiedListing()
    {
        await CleanDatabaseAsync();
        Guid orgId = await Sender.CreateOrganizationAsync();
        Guid categoryId = await Sender.CreateCategoryAsync("Finance");
        Guid prohibitedEvent = await Sender.CreateEventAsync(categoryId, DateTime.UtcNow.AddDays(10), orgId);
        (await Sender.Send(new UpdateEventCommand(CommandHelpers.ActorId, prohibitedEvent, "Guaranteed Crypto Return Workshop", "Earn fast", "Online"))).IsSuccess.Should().BeTrue();
        (await Sender.Send(new CreateTicketTypeCommand(CommandHelpers.ActorId, prohibitedEvent, "VIP", 10m, "USD", 20m))).IsSuccess.Should().BeTrue();

        Result blocked = await Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, prohibitedEvent, ValidAttestation));
        blocked.IsFailure.Should().BeTrue();
        blocked.Error.Code.Should().Be("Events.ProhibitedContent");

        // An established (unverified) organizer may list high-value tickets; screening still flags them for review.
        Guid pastEvent = await Sender.CreateEventAsync(categoryId, DateTime.UtcNow.AddDays(1), orgId);
        (await Sender.Send(new CreateTicketTypeCommand(CommandHelpers.ActorId, pastEvent, "GA", 10m, "USD", 10m))).IsSuccess.Should().BeTrue();
        (await Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, pastEvent, ValidAttestation))).IsSuccess.Should().BeTrue();
        await DbContext.Database.ExecuteSqlAsync(
            $"UPDATE events.events SET start_at_utc = now() - interval '2 days', end_at_utc = now() - interval '1 day' WHERE id = {pastEvent}");

        Guid flaggedEvent = await Sender.CreateEventAsync(categoryId, DateTime.UtcNow.AddDays(12), orgId);
        (await Sender.Send(new CreateTicketTypeCommand(CommandHelpers.ActorId, flaggedEvent, "VVIP", 3500m, "USD", 2m))).IsSuccess.Should().BeTrue();
        (await Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, flaggedEvent, ValidAttestation))).IsSuccess.Should().BeTrue();

        Result<ModerationQueueResponse> queue = await Sender.Send(new GetModerationQueueQuery());
        queue.IsSuccess.Should().BeTrue();
        queue.Value.FlaggedEvents.Should().Contain(e => e.EventId == flaggedEvent);
    }

    [Fact]
    public async Task Report_Takedown_And_EvidenceBundle_ShouldWorkEndToEnd()
    {
        await CleanDatabaseAsync();
        var ownerId = Guid.CreateVersion7();
        Guid orgId = await Sender.CreateOrganizationAsync(sellerReady: true, ownerId: ownerId);

        Guid categoryId = await Sender.CreateCategoryAsync("Arts");
        Result<Guid> eventResult = await Sender.Send(new CreateEventCommand(
            ownerId, orgId, categoryId, "Banned Show", "Test description", "Venue A", DateTime.UtcNow.AddDays(8), null, "USD"));
        eventResult.IsSuccess.Should().BeTrue();
        Guid eventId = eventResult.Value;
        (await Sender.Send(new CreateTicketTypeCommand(ownerId, eventId, "GA", 30m, "USD", 40m))).IsSuccess.Should().BeTrue();
        (await Sender.Send(new PublishEventCommand(ownerId, eventId, ValidAttestation, "198.51.100.7"))).IsSuccess.Should().BeTrue();

        Result<SubmitModerationReportResponse> report = await Sender.Send(new SubmitModerationReportCommand(
            eventId,
            null,
            "reporter@example.com",
            ModerationReportCategory.Copyright,
            "Unauthorized broadcast using trademarked assets.",
            "https://rights.example.com/notice/44"));
        report.IsSuccess.Should().BeTrue();
        report.Value.ReferenceNumber.Should().StartWith("RPT-");

        Result<ModerationQueueResponse> queue = await Sender.Send(new GetModerationQueueQuery());
        ModerationReportSummary queued = queue.Value.Reports.Single(r => r.Id == report.Value.Id);
        queued.ReporterEmail.Should().NotBeNullOrEmpty().And.NotContain("reporter@", "the queue shows a masked address");
        Result<ModerationReporterResponse> reporter = await Sender.Send(new GetModerationReporterQuery(report.Value.Id));
        reporter.Value.ReporterEmail.Should().Be("reporter@example.com");

        var moderatorId = Guid.CreateVersion7();
        Result takedown = await Sender.Send(new TakedownEventCommand(
            moderatorId,
            eventId,
            "COPYRIGHT",
            "Removed under verified IP takedown notice.",
            "IP-2026-44",
            report.Value.Id,
            SuspendOrganization: false,
            BlacklistIdentities: true,
            ClientIp: "10.0.0.5"));
        takedown.IsSuccess.Should().BeTrue();

        Result editAfterHold = await Sender.Send(new UpdateEventCommand(ownerId, eventId, "Sneaky Edit", "Desc", "Loc"));
        editAfterHold.Error.Should().Be(EventErrors.UnderLegalHold);

        await DbContext.Database.ExecuteSqlAsync(
            $"""
             INSERT INTO events.audit_log (id, organization_id, actor_id, action, target_id, outcome, occurred_at_utc)
             VALUES (gen_random_uuid(), {orgId}, {moderatorId}, 'test.denied', {eventId}, 1, now()),
                    (gen_random_uuid(), {orgId}, {moderatorId}, 'test.failed', {eventId}, 2, now())
             """);

        Result<EvidenceBundleResponse> bundle = await Sender.Send(new GetEventEvidenceBundleQuery(eventId));
        bundle.IsSuccess.Should().BeTrue();
        bundle.Value.Event.Status.Should().Be(nameof(EventStatus.TakenDown));
        bundle.Value.Event.LegalHold.Should().BeTrue();
        bundle.Value.SellerAgreements.Should().NotBeEmpty();
        bundle.Value.PublishAttestations.Should().HaveCount(1);
        bundle.Value.Revisions.Should().NotBeEmpty();
        bundle.Value.Reports.Should().ContainSingle(r => r.Id == report.Value.Id);
        bundle.Value.AuditLog.Should().ContainSingle(a => a.Action == "test.denied").Which.Outcome.Should().Be("Denied");
        bundle.Value.AuditLog.Should().ContainSingle(a => a.Action == "test.failed").Which.Outcome.Should().Be("Failed");
    }
}
