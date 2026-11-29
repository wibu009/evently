using Evently.Modules.Events.Application.Organizations.Seller;
using Evently.Modules.Events.Domain.Organizations;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Events.AddEventImage;
using Evently.Modules.Events.Application.Events.UpdateEventAppearance;
using Evently.Modules.Events.Application.Events.UpdateEventVenue;
using Evently.Modules.Events.Application.Organizations.AcceptInvitations;
using Evently.Modules.Events.Application.Organizations.InviteMember;
using Evently.Modules.Events.Application.Organizations.UpdateOrganization;
using Evently.Modules.Events.Application.TicketTypes.UpdateTicketTypeDesign;
using Evently.Modules.Events.Application.TicketTypes.UpdateTicketTypeDetails;
using Evently.Modules.Events.Application.Console.ChangeOrganizationStatus;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Categories.CreateCategory;
using Evently.Modules.Events.Application.Categories.GetCategories;
using Evently.Modules.Events.Application.Categories.GetCategory;
using Evently.Modules.Events.Application.Events.CreateEvent;
using Evently.Modules.Events.Application.Events.PublishEvent;
using EventPublishAttestationPolicy = Evently.Modules.Events.Domain.Events.EventPublishAttestationPolicy;
using Evently.Modules.Events.Application.Organizations.CreateOrganization;
using Evently.Modules.Events.Application.TicketTypes.CreateTicketType;
using Evently.Modules.Users.Application.Abstractions.Identity;
using Evently.Modules.Users.Application.Users.GetUserIdByEmail;
using Evently.Modules.Users.Application.Users.GrantRole;
using Evently.Modules.Users.Application.Users.RegisterUser;
using Evently.Modules.Users.Domain.Users;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Evently.Api.Seeding;

/// <summary>
/// Seeds a varied sample data set in development environments so a fresh docker-compose stack has something
/// real to look at: four users (staff, two organizers, a fan who also manages the demo organization) and the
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
    private const string DemoPassword = "Evently123!";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!environment.IsDevelopment() || !configuration.GetValue("SampleData:Enabled", false))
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

    private const string OrganizerEmail = "organizer@evently.local";
    private const string MemberEmail = "member@evently.local";
    private const string PromoterEmail = "promoter@evently.local";

    private async Task SeedAsync(CancellationToken stoppingToken)
    {
        await using AsyncServiceScope scope = serviceScopeFactory.CreateAsyncScope();
        ISender sender = scope.ServiceProvider.GetRequiredService<ISender>();

        // Users first: every organization in the catalog belongs to one of them.
        await SeedUsersAsync(sender);
        await SeedCatalogAsync(sender, stoppingToken);
    }

    private async Task SeedCatalogAsync(ISender sender, CancellationToken cancellationToken)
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

        foreach (SampleCatalog.Organization organization in SampleCatalog.Organizations)
        {
            try
            {
                await SeedOrganizationAsync(sender, organization, categories, cancellationToken);
            }
#pragma warning disable CA1031 // One broken sample organization must not stop the others.
            catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
            {
                logger.LogWarning(exception, "Sample organization {Organization} failed", organization.Name);
            }
        }

        logger.LogInformation(
            "Seeded sample catalog: {Organizations} organizations, {Events} events",
            SampleCatalog.Organizations.Length,
            SampleCatalog.Organizations.Sum(o => o.Events.Length));
    }

    private async Task SeedOrganizationAsync(
        ISender sender,
        SampleCatalog.Organization organization,
        Dictionary<string, Guid> categories,
        CancellationToken cancellationToken)
    {
        Result<Guid> owner = await sender.Send(new GetUserIdByEmailQuery(organization.OwnerEmail), cancellationToken);
        if (owner.IsFailure)
        {
            logger.LogWarning("Sample organization {Organization} skipped: {Email} is missing", organization.Name, organization.OwnerEmail);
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

        // The organization is the seller of record: its legal details and the accepted agreement come before any paid event.
        SampleCatalog.Seller seller = organization.Seller;
        if (Succeeded(
                await sender.Send(
                    new UpdateSellerProfileCommand(
                        owner.Value, organizationId, seller.EntityType, seller.LegalName, seller.CountryCode, seller.TaxId,
                        seller.Address, seller.BillingEmail, seller.VatRegistered),
                    cancellationToken),
                "record the seller of",
                organization.Name))
        {
            Succeeded(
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

            await AddDemoManagerAsync(sender, owner.Value, organizationId, cancellationToken);
        }

        foreach (SampleCatalog.Event seedEvent in organization.Events)
        {
            if (categories.TryGetValue(seedEvent.Category, out Guid categoryId))
            {
                await SeedEventAsync(sender, owner.Value, organizationId, categoryId, seedEvent, cancellationToken);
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
                MemberEmail))
        {
            Succeeded(
                await sender.Send(new AcceptInvitationsCommand(member.Value, MemberEmail), cancellationToken),
                "accept the demo invitation",
                MemberEmail);
        }
    }

    private async Task SeedEventAsync(
        ISender sender,
        Guid actorId,
        Guid organizationId,
        Guid categoryId,
        SampleCatalog.Event seedEvent,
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
                startsAtUtc.AddHours(seedEvent.DurationHours)),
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
                    actorId, eventId, look.Layout, look.Typeface, look.Texture,
                    look.Accent, look.Background, look.Foreground, look.Tagline, HeroBannerUrl: null),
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

        foreach (SampleCatalog.Tier tier in seedEvent.Tiers)
        {
            await SeedTierAsync(sender, actorId, eventId, seedEvent.Title, tier, cancellationToken);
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
        CancellationToken cancellationToken)
    {
        Result<Guid> created = await sender.Send(
            new CreateTicketTypeCommand(actorId, eventId, tier.Name, tier.Price, "USD", tier.Quantity),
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
            // Evently staff (Console only), two organizers (Studio) and a fan who also manages the demo organization.
            new RegisterUserCommand("admin@evently.local", DemoPassword, "Ada", "Admin", EmailVerified: true),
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

        foreach (RegisterUserCommand command in demoUsers)
        {
            await RegisterDemoUserWithRetryAsync(sender, command);
        }

        // The demo administrator gets the role in Evently (permissions) and at Keycloak
        // (second factor + Console access), exactly like a real role grant.
        Result granted = await sender.Send(new GrantRoleCommand("admin@evently.local", Role.Administrator.Name));
        if (granted.IsFailure)
        {
            logger.LogWarning("Could not grant the demo administrator role: {Error}", granted.Error.Description);
        }
    }

    /// <summary>
    /// Registers a demo user, retrying briefly so that orchestrations that gate on
    /// container start (rather than IdP health) still succeed on a cold first run.
    /// </summary>
    private async Task RegisterDemoUserWithRetryAsync(ISender sender, RegisterUserCommand command)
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
                    logger.LogInformation("Seeded demo user {Email}", command.Email);
                }
                else if (result.Error == IdentityProviderErrors.EmailIsNotUnique)
                {
                    logger.LogInformation("Demo user {Email} already exists", command.Email);
                }
                else
                {
                    logger.LogWarning("Sample data seeding failed while registering {Email}: {Error}", command.Email, result.Error.Description);
                }

                return;
            }
            catch (Exception exception)
            {
                if (attempt >= maxAttempts)
                {
                    logger.LogWarning(
                        exception,
                        "Sample data seeding could not reach the identity provider while registering {Email}",
                        command.Email);

                    return;
                }

                logger.LogInformation(
                    "Identity provider not reachable yet; retrying demo user {Email} ({Attempt}/{Max})",
                    command.Email,
                    attempt,
                    maxAttempts);

                await Task.Delay(TimeSpan.FromSeconds(delaySeconds));

                attempt++;
            }
        }
    }
}
