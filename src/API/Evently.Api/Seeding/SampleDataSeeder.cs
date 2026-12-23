using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Money;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Categories.CreateCategory;
using Evently.Modules.Events.Application.Categories.GetCategories;
using Evently.Modules.Events.Application.Categories.GetCategory;
using Evently.Modules.Events.Application.Events.AddEventImage;
using Evently.Modules.Events.Application.Events.CreateEvent;
using Evently.Modules.Events.Application.Events.PublishEvent;
using Evently.Modules.Events.Application.Events.UpdateEventAppearance;
using Evently.Modules.Events.Application.Events.UpdateEventContentBlocks;
using Evently.Modules.Events.Application.Events.UpdateEventVenue;
using Evently.Modules.Events.Application.TicketTypes.CreateTicketType;
using Evently.Modules.Events.Application.TicketTypes.UpdateTicketTypeDesign;
using Evently.Modules.Events.Application.TicketTypes.UpdateTicketTypeDetails;
using Evently.Modules.Organizations.Application.Organizations.AcceptInvitations;
using Evently.Modules.Organizations.Application.Organizations.ChangeOrganizationStatus;
using Evently.Modules.Organizations.Application.Organizations.CreateOrganization;
using Evently.Modules.Organizations.Application.Organizations.GetMyOrganizations;
using Evently.Modules.Organizations.Application.Organizations.InviteMember;
using Evently.Modules.Organizations.Application.Organizations.Seller;
using Evently.Modules.Organizations.Application.Organizations.UpdateOrganization;
using Evently.Modules.Organizations.Application.Organizations.UpdateOrganizationAppearance;
using Evently.Modules.Users.Application.Abstractions.Identity;
using Evently.Modules.Users.Application.Users.GetUserIdByEmail;
using Evently.Modules.Users.Application.Users.RegisterUser;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using static Evently.Api.Seeding.DemoCredentials;
using EventPublishAttestationPolicy = Evently.Modules.Events.Domain.Events.EventPublishAttestationPolicy;

namespace Evently.Api.Seeding;

/// <summary>
/// Seeds a varied sample data set in development environments so a fresh docker-compose stack has something
/// real to look at: three users (two organizers and a fan who also manages the demo organization) and the
/// <see cref="SampleCatalog"/> (three organizations in every moderation state, 21 designed events with photos,
/// clips, YouTube embeds, map pins, zones and perks).
///
/// Everything goes through the module commands, so the real integration event flow runs: publishing propagates
/// events to the Ticketing and Attendance replicas, registering a user provisions the Keycloak account.
///
/// Seeding is skipped once categories exist; any failure is logged and never stops the host.
/// </summary>
internal sealed class SampleDataSeeder(
    IServiceScopeFactory serviceScopeFactory,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<SampleDataSeeder> logger) : BackgroundService
{
    private const string AiOrganizationSlug = "ai-sandbox";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!SampleDataFlags.Enabled(configuration, environment))
        {
            return;
        }

        logger.LogInformation("Seeding sample data");

        try
        {
            await SeedAsync(stoppingToken);
        }
#pragma warning disable CA1031 // Sample data is a development convenience: it must never take the API down.
        catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
        {
            logger.LogError(exception, "Sample data seeding failed; the API keeps running");
        }
    }

    private async Task SeedAsync(CancellationToken stoppingToken)
    {
        await using AsyncServiceScope scope = serviceScopeFactory.CreateAsyncScope();
        ISender sender = scope.ServiceProvider.GetRequiredService<ISender>();
        IDbConnectionFactory dbConnectionFactory = scope.ServiceProvider.GetRequiredService<IDbConnectionFactory>();

        // Users first: every organization in the catalog belongs to one of them.
        await SeedUsersAsync(sender);
        if (AiAgentAccountsEnabled)
        {
            await SeedAiWorkspaceAsync(sender, stoppingToken);
        }

        await SeedCatalogAsync(sender, dbConnectionFactory, stoppingToken);
        await SeedShowcaseAsync(sender, dbConnectionFactory, stoppingToken);
    }

    /// <summary>Adds the showcase organizations that are not there yet, so a database that already has data gets them too.</summary>
    private async Task SeedShowcaseAsync(ISender sender, IDbConnectionFactory dbConnectionFactory, CancellationToken cancellationToken)
    {
        Result<IReadOnlyCollection<CategoryResponse>> categories = await sender.Send(new GetCategoriesQuery(), cancellationToken);
        if (categories.IsFailure)
        {
            return;
        }

        var categoryIds = categories.Value
            .GroupBy(c => c.Name, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.Ordinal);

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);
        HashSet<string> existing =
        [
            .. await connection.QueryAsync<string>(
                new CommandDefinition("SELECT slug FROM organizations.organizations", cancellationToken: cancellationToken))
        ];

        SampleCatalog.Organization[] missing = [.. SampleShowcase.Organizations.Where(o => !existing.Contains(o.Slug))];
        await SeedOrganizationsAsync(sender, dbConnectionFactory, missing, categoryIds, cancellationToken);
        logger.LogInformation("Seeded the design showcase: {Added} organizations added", missing.Length);
    }

    private async Task SeedCatalogAsync(ISender sender, IDbConnectionFactory dbConnectionFactory, CancellationToken cancellationToken)
    {
        Result<IReadOnlyCollection<CategoryResponse>> existing = await sender.Send(new GetCategoriesQuery(), cancellationToken);
        if (existing.IsSuccess && existing.Value.Count > 0)
        {
            logger.LogInformation("Sample data seeding skipped: the catalog already contains data");
            return;
        }

        var categories = new Dictionary<string, Guid>(StringComparer.Ordinal);
        foreach (string name in SampleCatalog.Categories)
        {
            Result<Guid> created = await sender.Send(new CreateCategoryCommand(name), cancellationToken);
            if (created.IsSuccess)
            {
                categories[name] = created.Value;
            }
            else
            {
                logger.LogWarning("Sample category {Category} failed: {Error}", name, created.Error.Description);
            }
        }

        await SeedOrganizationsAsync(sender, dbConnectionFactory, SampleCatalog.Organizations, categories, cancellationToken);

        logger.LogInformation(
            "Seeded sample catalog: {Organizations} organizations, {Events} events",
            SampleCatalog.Organizations.Length,
            SampleCatalog.Organizations.Sum(o => o.Events.Length));
    }

    private async Task SeedOrganizationsAsync(
        ISender sender,
        IDbConnectionFactory dbConnectionFactory,
        SampleCatalog.Organization[] organizations,
        Dictionary<string, Guid> categories,
        CancellationToken cancellationToken)
    {
        foreach (SampleCatalog.Organization organization in organizations)
        {
            try
            {
                await SeedOrganizationAsync(sender, dbConnectionFactory, organization, categories, cancellationToken);
            }
#pragma warning disable CA1031 // One broken sample organization must not stop the others.
            catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
            {
                logger.LogWarning(exception, "Sample organization {Organization} failed", organization.Name);
            }
        }
    }

    private async Task SeedOrganizationAsync(
        ISender sender,
        IDbConnectionFactory dbConnectionFactory,
        SampleCatalog.Organization organization,
        Dictionary<string, Guid> categories,
        CancellationToken cancellationToken)
    {
        Result<Guid> owner = await sender.Send(new GetUserIdByEmailQuery(organization.OwnerEmail), cancellationToken);
        if (owner.IsFailure)
        {
            logger.LogWarning("Sample organization {Organization} skipped: its owner account is missing", organization.Name);
            return;
        }

        Result<Guid> created = await sender.Send(
            new CreateOrganizationCommand(owner.Value, organization.OwnerEmail, organization.Name, organization.Slug),
            cancellationToken);
        if (!Succeeded(created, "create the organization", organization.Name))
        {
            return;
        }

        Guid organizationId = created.Value;
        Succeeded(
            await sender.Send(new UpdateOrganizationCommand(owner.Value, organizationId, organization.Name, organization.Description), cancellationToken),
            "describe the organization",
            organization.Name);

        if (organization.Look is { } orgLook)
        {
            Succeeded(
                await sender.Send(
                    new UpdateOrganizationAppearanceCommand(
                        owner.Value,
                        organizationId,
                        orgLook.Page.Layout,
                        orgLook.Page.Typeface,
                        orgLook.Page.Texture,
                        orgLook.Page.SurfaceStyle,
                        orgLook.Page.CornerStyle,
                        orgLook.Page.OrnamentStyle,
                        orgLook.Page.HeadlineStyle,
                        orgLook.EventListStyle,
                        orgLook.Page.Accent,
                        orgLook.Page.Background,
                        orgLook.Page.Foreground,
                        orgLook.Page.DarkAccent,
                        orgLook.Page.DarkBackground,
                        orgLook.Page.DarkForeground,
                        orgLook.Page.Tagline,
                        orgLook.HeroBannerUrl,
                        orgLook.LogoUrl,
                        orgLook.WebsiteUrl,
                        orgLook.Location),
                    cancellationToken),
                "design the organization landing page",
                organization.Name);
        }

        // The organization is the seller of record: its legal details and the accepted agreement come before any paid event.
        SampleCatalog.Seller seller = organization.Seller;
        bool sellerAccepted = false;
        if (Succeeded(
                await sender.Send(
                    new UpdateSellerProfileCommand(
                        owner.Value, organizationId, seller.EntityType, seller.LegalName, seller.CountryCode, seller.TaxId,
                        seller.Address, seller.BillingEmail, seller.VatRegistered),
                    cancellationToken),
                "record the seller of",
                organization.Name))
        {
            sellerAccepted = Succeeded(
                await sender.Send(new AcceptSellerAgreementCommand(owner.Value, organizationId, SellerAgreement.CurrentVersion, SellerAgreement.TextSha256, IpAddress: null, UserAgent: "sample-data-seeder"), cancellationToken),
                "accept the seller agreement for",
                organization.Name);
        }

        if (organization.Setup == SampleCatalog.OrganizationSetup.Verified)
        {
            // Vetted the way Console staff would: no unverified limits on the main sample catalog.
            Succeeded(
                await sender.Send(new ChangeOrganizationStatusCommand(Guid.Empty, organizationId, OrganizationStatusAction.Verify, "Demo organizer"), cancellationToken),
                "verify the organization",
                organization.Name);

            if (organization.HasDemoManager)
            {
                await AddDemoManagerAsync(sender, owner.Value, organizationId, cancellationToken);
            }
        }

        await WaitForEventsOrganizationReplicaAsync(
            dbConnectionFactory,
            organizationId,
            owner.Value,
            expectVerified: organization.Setup == SampleCatalog.OrganizationSetup.Verified,
            requireSeller: sellerAccepted,
            organization.Name,
            cancellationToken);

        // Sample prices are written in the usual currency of the seller's country.
        string currency = Currencies.ForCountry(organization.Seller.CountryCode);

        foreach (SampleCatalog.Event seedEvent in organization.Events)
        {
            if (categories.TryGetValue(seedEvent.Category, out Guid categoryId))
            {
                await SeedEventAsync(sender, owner.Value, organizationId, categoryId, seedEvent, currency, cancellationToken);
            }
        }

        if (organization.Setup == SampleCatalog.OrganizationSetup.Suspended)
        {
            // After publishing: the page stays up, sales stop, the Console lists it under Suspended.
            Succeeded(
                await sender.Send(new ChangeOrganizationStatusCommand(Guid.Empty, organizationId, OrganizationStatusAction.Suspend, "Chargeback spike under review"), cancellationToken),
                "suspend the organization",
                organization.Name);
        }
    }

    /// <summary>The demo fan also manages the demo organization, so the Team page and role checks have someone to show.</summary>
    private async Task AddDemoManagerAsync(ISender sender, Guid ownerId, Guid organizationId, CancellationToken cancellationToken)
    {
        Result<Guid> member = await sender.Send(new GetUserIdByEmailQuery(MemberEmail), cancellationToken);
        if (member.IsFailure)
        {
            return;
        }

        if (Succeeded(
                await sender.Send(new InviteMemberCommand(ownerId, organizationId, MemberEmail, OrganizationRole.Manager), cancellationToken),
                "invite the demo manager",
                "the demo member"))
        {
            Succeeded(
                await sender.Send(new AcceptInvitationsCommand(member.Value, MemberEmail), cancellationToken),
                "accept the demo invitation",
                "the demo member");
        }
    }

    private async Task SeedEventAsync(
        ISender sender,
        Guid actorId,
        Guid organizationId,
        Guid categoryId,
        SampleCatalog.Event seedEvent,
        string currency,
        CancellationToken cancellationToken)
    {
        DateTime startsAtUtc = DateTime.UtcNow.Date.AddDays(seedEvent.StartsInDays).AddHours(seedEvent.StartHourUtc);

        Result<Guid> created = await sender.Send(
            new CreateEventCommand(
                actorId,
                organizationId,
                categoryId,
                seedEvent.Title,
                seedEvent.Description,
                seedEvent.Location,
                startsAtUtc,
                startsAtUtc.AddHours(seedEvent.DurationHours),
                currency),
            cancellationToken);
        if (!Succeeded(created, "create the event", seedEvent.Title))
        {
            return;
        }

        Guid eventId = created.Value;
        SampleCatalog.Look look = seedEvent.Look;

        Succeeded(
            await sender.Send(
                new UpdateEventAppearanceCommand(
                    actorId,
                    eventId,
                    look.Layout,
                    look.Typeface,
                    look.Texture,
                    look.Accent,
                    look.Background,
                    look.Foreground,
                    look.Tagline,
                    HeroBannerUrl: null,
                    look.SurfaceStyle,
                    look.CornerStyle,
                    look.OrnamentStyle,
                    look.HeadlineStyle,
                    look.DarkAccent,
                    look.DarkBackground,
                    look.DarkForeground),
                cancellationToken),
            "design the event page",
            seedEvent.Title);

        Succeeded(
            await sender.Send(
                new UpdateEventVenueCommand(actorId, eventId, seedEvent.Venue.Name, seedEvent.Venue.Latitude, seedEvent.Venue.Longitude, VenueMapUrl: null),
                cancellationToken),
            "pin the venue",
            seedEvent.Title);

        bool hasCover = false;
        foreach (string url in seedEvent.Media)
        {
            bool isPhoto = url.Contains("images.unsplash.com", StringComparison.Ordinal);
            Result<Guid> added = await sender.Send(
                new AddEventImageCommand(actorId, eventId, url, SetAsCover: isPhoto && !hasCover),
                cancellationToken);
            bool ok = Succeeded(added, "add media to", seedEvent.Title);
            hasCover |= isPhoto && ok;
        }

        if (seedEvent.Sections is { } sections)
        {
            Succeeded(
                await sender.Send(new UpdateEventContentBlocksCommand(actorId, eventId, sections), cancellationToken),
                "add the page sections of",
                seedEvent.Title);
        }

        foreach (SampleCatalog.Tier tier in seedEvent.Tiers)
        {
            await SeedTierAsync(sender, actorId, eventId, seedEvent.Title, tier, currency, cancellationToken);
        }

        Succeeded(await sender.Send(new PublishEventCommand(
            actorId,
            eventId,
            new PublishAttestationInput(
                EventPublishAttestationPolicy.CurrentVersion,
                EventPublishAttestationPolicy.TextSha256,
                null,
                null,
                "sample-data-seeder")), cancellationToken), "publish", seedEvent.Title);
    }

    private async Task SeedTierAsync(
        ISender sender,
        Guid actorId,
        Guid eventId,
        string eventTitle,
        SampleCatalog.Tier tier,
        string currency,
        CancellationToken cancellationToken)
    {
        Result<Guid> created = await sender.Send(
            new CreateTicketTypeCommand(actorId, eventId, tier.Name, tier.Price, currency, tier.Quantity),
            cancellationToken);
        if (!Succeeded(created, $"create the tier {tier.Name} for", eventTitle))
        {
            return;
        }

        TicketPerkInput[] perks = (tier.Perks ?? []).Select(p => new TicketPerkInput(p.Kind, p.Title, p.Detail, p.ImageUrl)).ToArray();
        Succeeded(
            await sender.Send(
                new UpdateTicketTypeDetailsCommand(actorId, created.Value, tier.Description, tier.Zone, tier.CompareAtPrice, tier.MaxPerOrder, perks),
                cancellationToken),
            $"describe the tier {tier.Name} for",
            eventTitle);

        if (tier.Color is not null)
        {
            Succeeded(
                await sender.Send(new UpdateTicketTypeDesignCommand(actorId, created.Value, tier.Color, BackgroundImageUrl: null), cancellationToken),
                $"color the tier {tier.Name} for",
                eventTitle);
        }
    }

    private async Task WaitForEventsOrganizationReplicaAsync(
        IDbConnectionFactory dbConnectionFactory,
        Guid organizationId,
        Guid ownerId,
        bool expectVerified,
        bool requireSeller,
        string organizationName,
        CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT CASE WHEN EXISTS (
                SELECT 1
                FROM events.organizations o
                JOIN events.organization_members m
                  ON m.organization_id = o.id
                 AND m.user_id = @OwnerId
                 AND m.is_member = TRUE
                WHERE o.id = @OrganizationId
                  AND (@ExpectVerified = FALSE OR o.status = 1)
                  AND (@RequireSeller = FALSE OR o.seller_agreement_version IS NOT NULL)
            ) THEN TRUE ELSE FALSE END;
            """;

        DateTime deadline = DateTime.UtcNow.AddSeconds(60);
        while (DateTime.UtcNow < deadline)
        {
            await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);
            bool ready = await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
                sql,
                new
                {
                    OrganizationId = organizationId,
                    OwnerId = ownerId,
                    ExpectVerified = expectVerified,
                    RequireSeller = requireSeller
                },
                cancellationToken: cancellationToken));

            if (ready)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(250), cancellationToken);
        }

        logger.LogWarning(
            "Timed out waiting for organization {Organization} ({OrganizationId}) to replicate into events schema",
            organizationName,
            organizationId);
    }

    private bool Succeeded(Result result, string action, string subject)
    {
        if (result.IsFailure)
        {
            logger.LogWarning("Sample data: could not {Action} {Subject}: {Error}", action, subject, result.Error.Description);
        }

        return result.IsSuccess;
    }

    private async Task SeedUsersAsync(ISender sender)
    {
        RegisterUserCommand[] demoUsers =
        [
            // Two organizers (Studio) and a fan who also manages the demo organization.
            new RegisterUserCommand(OrganizerEmail, DemoPassword, "Olivia", "Organizer", EmailVerified: true),
            new RegisterUserCommand(PromoterEmail, DemoPassword, "Pia", "Promoter", EmailVerified: true),
            new RegisterUserCommand(MemberEmail, DemoPassword, "Max", "Member", EmailVerified: true),


            // Fans who buy the sample orders (Ticketing's dev seeder places them once these replicate).
            new RegisterUserCommand("lena.kraus@fans.evently.local", DemoPassword, "Lena", "Kraus", EmailVerified: true),
            new RegisterUserCommand("tobias.becker@fans.evently.local", DemoPassword, "Tobias", "Becker", EmailVerified: true),
            new RegisterUserCommand("amira.haddad@fans.evently.local", DemoPassword, "Amira", "Haddad", EmailVerified: true),
            new RegisterUserCommand("jonas.weber@fans.evently.local", DemoPassword, "Jonas", "Weber", EmailVerified: true),
            new RegisterUserCommand("sofia.romano@fans.evently.local", DemoPassword, "Sofia", "Romano", EmailVerified: true),
            new RegisterUserCommand("minh.nguyen@fans.evently.local", DemoPassword, "Minh", "Nguyen", EmailVerified: true),
            new RegisterUserCommand("clara.schmidt@fans.evently.local", DemoPassword, "Clara", "Schmidt", EmailVerified: true),
            new RegisterUserCommand("david.okafor@fans.evently.local", DemoPassword, "David", "Okafor", EmailVerified: true),
            new RegisterUserCommand("yuki.tanaka@fans.evently.local", DemoPassword, "Yuki", "Tanaka", EmailVerified: true),
            new RegisterUserCommand("paul.fischer@fans.evently.local", DemoPassword, "Paul", "Fischer", EmailVerified: true)
        ];

        for (int i = 0; i < demoUsers.Length; i++)
        {
            await RegisterDemoUserWithRetryAsync(sender, demoUsers[i], $"{i + 1} of {demoUsers.Length}");
        }

        if (AiAgentAccountsEnabled)
        {
            // Its own sign-in, so agents never share the developer's session or authenticator. The staff counterpart is
            // created by the Console host in the staff realm.
            await RegisterDemoUserWithRetryAsync(sender, new RegisterUserCommand(AiOrganizerEmail, DemoPassword, "AI", "Organizer", EmailVerified: true, OtpSecret: AiOtpSecret), "AI organizer");
        }
    }

    private bool AiAgentAccountsEnabled => SampleDataFlags.AiAgentAccounts(configuration, environment);

    /// <summary>
    /// A private organization for the AI organizer: a sandbox with a ready seller of record and no events, so agents
    /// can create, publish, sell and delete without touching the sample catalog. Runs on every start (the catalog
    /// seeding is skipped once it has data) and does nothing when the organization already exists.
    /// </summary>
    private async Task SeedAiWorkspaceAsync(ISender sender, CancellationToken cancellationToken)
    {
        Result<Guid> owner = await sender.Send(new GetUserIdByEmailQuery(AiOrganizerEmail), cancellationToken);
        if (owner.IsFailure)
        {
            logger.LogWarning("AI sandbox organization skipped: the AI organizer account is missing");
            return;
        }

        Result<IReadOnlyList<MyOrganizationResponse>> mine = await sender.Send(new GetMyOrganizationsQuery(owner.Value), cancellationToken);
        if (mine.IsSuccess && mine.Value.Any(o => o.Slug == AiOrganizationSlug))
        {
            return;
        }

        const string name = "AI Sandbox";
        Result<Guid> created = await sender.Send(
            new CreateOrganizationCommand(owner.Value, AiOrganizerEmail, name, AiOrganizationSlug),
            cancellationToken);
        if (!Succeeded(created, "create the organization", name))
        {
            return;
        }

        Succeeded(
            await sender.Send(
                new UpdateOrganizationCommand(owner.Value, created.Value, name, "Scratch organization for AI agents working in development."),
                cancellationToken),
            "describe the organization",
            name);

        if (Succeeded(
                await sender.Send(
                    new UpdateSellerProfileCommand(
                        owner.Value, created.Value, SellerEntityType.Business, "AI Sandbox GmbH", "DE", "DE000000002",
                        "Teststrasse 2, 10115 Berlin", "ai.organizer@evently.local", VatRegistered: true),
                    cancellationToken),
                "record the seller of",
                name))
        {
            Succeeded(
                await sender.Send(
                    new AcceptSellerAgreementCommand(owner.Value, created.Value, SellerAgreement.CurrentVersion, SellerAgreement.TextSha256, IpAddress: null, UserAgent: "sample-data-seeder"),
                    cancellationToken),
                "accept the seller agreement for",
                name);
        }
    }

    /// <summary>
    /// Registers a demo user, retrying briefly so that orchestrations that gate on
    /// container start (rather than IdP health) still succeed on a cold first run.
    /// </summary>
    private async Task RegisterDemoUserWithRetryAsync(ISender sender, RegisterUserCommand command, string label)
    {
        const int maxAttempts = 5;
        const int delaySeconds = 10;

        int attempt = 1;

        while (true)
        {
            try
            {
                Result<Guid> result = await sender.Send(command);

                if (result.IsSuccess)
                {
                    logger.LogInformation("Seeded demo user {Label}", label);
                }
                else if (result.Error == IdentityProviderErrors.EmailIsNotUnique)
                {
                    logger.LogInformation("Demo user {Label} already exists", label);
                }
                else
                {
                    logger.LogWarning("Sample data seeding failed while registering demo user {Label}: {Error}", label, result.Error.Description);
                }

                return;
            }
            catch (Exception exception)
            {
                if (attempt >= maxAttempts)
                {
                    logger.LogWarning(
                        exception,
                        "Sample data seeding could not reach the identity provider while registering demo user {Label}",
                        label);

                    return;
                }

                logger.LogInformation(
                    "Identity provider not reachable yet; retrying demo user {Label} ({Attempt}/{Max})",
                    label,
                    attempt,
                    maxAttempts);

                await Task.Delay(TimeSpan.FromSeconds(delaySeconds));

                attempt++;
            }
        }
    }
}
