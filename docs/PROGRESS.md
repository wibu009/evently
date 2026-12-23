# Evently — progress log (handoff)

> Living log so any agent can pick up the work. Update after every meaningful step.
> Product direction: `docs/marketplace-plan.md`. Nothing is committed yet — the whole
> working tree is uncommitted on branch `develop` (some of `src/Web/src` is `git add`-staged from file moves).

## How to build / test

```powershell
dotnet build Evently.sln -v q            # analyzers are strict: warnings = errors (Sonar + AnalysisMode All)
dotnet test test/Modules/Ticketing/Evently.Modules.Ticketing.Saga.UnitTests      # fast, in-memory
dotnet test test/Modules/Ticketing/Evently.Modules.Ticketing.Domain.UnitTests
dotnet test test/Modules/Ticketing/Evently.Modules.Ticketing.IntegrationTests   # Testcontainers (Docker), ~1 min
cd src/Web; npx tsc -p tsconfig.app.json --noEmit; npx vite build
docker compose up -d --build            # full stack; Keycloak imports a realm only when it does not exist yet
```

Gotchas:
- Migration files must use file-scoped namespace + `#pragma warning disable CA1861` (copy the header of an existing one).
- EF generated an `xmin` column for the saga row-version — it was removed by hand from the migration (Postgres has it built in).
- Bash heredocs with quotes sometimes break in this environment; write scripts to files instead.

## Done (verified: solution builds, tests listed below pass)

### Earlier sessions (this agent)
- Frontend rebuilt: design system ("gig poster": ink/paper/volt/flare, Bricolage + Geist + JetBrains Mono),
  feature-first structure `src/Web/src/{app,shared,features/*,backstage}`; storefront pages rewritten.
- Auth/session fixes (guest cache wipes, missing Toaster, wrong `cn` import, /login 404, permission flash).
- Ticketing: customer-driven **Stripe PaymentIntents** (Payment Element) + fake gateway for Development,
  verified webhooks, reconcile-from-gateway, startup config validation, `.env.example`.
- **OrderFulfillmentSaga** (MassTransit state machine, Postgres `ticketing.order_fulfillments`).
  Tests: Saga.UnitTests 10/10, Ticketing.IntegrationTests 59/59, Ticketing.Domain.UnitTests 62/62.
- Security: IDOR fixes (orders/tickets/payments/transfer/profile), ticket code rotates on transfer,
  check-in bound to event (`WrongEvent`), drafts hidden from public `GET /events/{id}`,
  Backstage policy (`azp=evently-backstage` + acr≥2) on organizer endpoints.
- Outbox/inbox retry with backoff + dead-letter in all modules (+ migrations).
- Fixed integration events that could not deserialize (`occuredOnUtc` typo).
- Keycloak realm: `administrator` role, `evently-backstage` client + browser flow (deny non-operators, OTP).
- Users: `GrantRoleCommand` (Evently role + Keycloak realm role); seeder grants admin.
- Events: page design model (`EventPageDesign`: layout/typeface/texture/palette with WCAG contrast,
  tagline, hero), media gallery (`EventMedia.Parse`: image/mp4/YouTube/Vimeo, safe ids).

### Current session — marketplace pivot (see plan)
- `docs/marketplace-plan.md` written.
- Events domain: `Organization` aggregate (`Domain/Organizations/*`: roles Owner/Manager/Finance/DoorStaff,
  capability matrix, invitations by email, last-owner guard, domain events).
- `Event`: `OrganizationId`, `PublishedAtUtc` (`Publish(utcNow)`), venue (`VenueName`, `Latitude`,
  `Longitude`, `VenueMapUrl`, `UpdateVenue`).
- `TicketType`: `Description`, `Zone`, `CompareAtPrice`, `MaxPerOrder`, `Perks` (`TicketPerk`: Perk/Gift,
  title, detail, image) via `UpdateDetails`.
- `ICurrentActor.VerifiedEmail` (email claim only when `email_verified`).
- Events.Application: `Abstractions/Organizations/OrganizationScope.cs` (IOrganizationRequest +
  IOrganizationScoped/IEventScoped/ITicketTypeScoped, IOrganizationAccessReader) and
  `OrganizationAccessBehavior` (tenant isolation, 404 on foreign targets).
- All event / ticket-type commands now carry `ActorId` (+ `OrganizationId` for CreateEvent) and declare
  `RequiredCapability` — **callers not updated yet** (see In progress).
- Events.Application compiles. New use cases in `Application/Organizations/*` (Create, Update, Invite,
  ChangeMemberRole, RemoveMember, AcceptInvitations, GetMyOrganizations, GetOrganization,
  GetOrganizationEvents), `Events/UpdateEventVenue`, `TicketTypes/UpdateTicketTypeDetails`.

## Done this session (verified)
- Events module multi-tenant core: domain + Application use cases + Infrastructure
  (`Infrastructure/Organizations/*`: repository, EF configs, Dapper `OrganizationAccessReader`),
  `OrganizationAccessBehavior` registered as open-generic pipeline behavior in `EventsModule`.
- Studio endpoints (`Presentation/Organizations/*`): `POST /organizations`, `GET /organizations/mine`
  (also accepts pending invites for the verified email), `GET|PUT /organizations/{id}`,
  `POST /organizations/{id}/members`, `PUT|DELETE /organizations/{id}/members/{memberId}`,
  `GET /organizations/{id}/events`, `PUT /events/{id}/venue`, `PUT /ticket-types/{id}/details`,
  `GET /events/{id}/manage` (now org-scoped via `GetManagedEventQuery`).
- Event endpoints no longer use the global `events:update` permission — org role decides.
  `GET /events` (all orgs, drafts) restricted to platform staff (was anonymous!).
- Seeder: users admin@ (platform staff), organizer@ (owns org "Evently Demo Promotions", slug
  `evently-demo`, owns all sample events), member@ (fan). Password `Evently123!`.
- Migration `Organizations_Venue_Tiers_And_Page_Design` (Events). All 4 modules: no pending model changes.
- Tests: Events.Domain.UnitTests 13/13, Events.IntegrationTests 49/49 (incl. new
  `Organizations/OrganizationIsolationTests`: foreign org denied, door staff can't edit, only owners invite).
- Solution builds clean.

## Known gaps / TODO right now
- Keycloak `evently-backstage` flow still DENIES users without realm role `administrator` → the organizer
  can't log in to Studio yet. Must be replaced by the Studio client (see Next).
- `BackstagePolicies.Operator` is still the gate name for Studio endpoints (rename to Studio policies).
- Frontend calls that changed shape (FE not updated yet):
  `POST|GET /organizations/{orgId}/promo-codes` (was `/promo-codes`), `PUT promo-codes/{id}/deactivate` (org-scoped),
  `PUT attendees/check-in-by-code` body `{ ticketCode, eventId }` (eventId now REQUIRED),
  `PUT attendees/check-in` body `{ eventId, ticketId }` (manual guest-list check-in by door staff),
  `GET event-statistics/{eventId}` (org members only), `PUT payments/{id}/refund` (org Finance/Owner + step-up).
  `GET events/{id}` now also returns organizationId/organizerName/organizerSlug, venue fields and per-tier
  description/zone/compareAtPrice/maxPerOrder/perks[].
- Organization suspension is not replicated to Ticketing/Attendance yet (only memberships are).

## Done: multi-tenancy across modules (verified, all tests green)
- Shared kernel `Common.Domain/Organizations`: `OrganizationRole`, `OrganizationCapability`, role matrix
  (`OrganizationRoles.Allows`), `OrganizationAccess` (`Denied` = 404 "Organizations.NotFound", `Grants`, `Failure<T>`).
- Events publishes `OrganizationMembershipChangedIntegrationEvent` (Events.IntegrationEvents/Organizations) on
  create/accept/role change/remove, and `EventPublishedIntegrationEvent.OrganizationId`.
- Ticketing + Attendance keep a replica table `<schema>.organization_members` (PK user_id+organization_id,
  `is_member` tombstones, last-writer-wins on `changed_at_utc` so late/duplicate messages can't resurrect access).
  Each module has its own `OrganizationAccessBehavior` + Dapper `OrganizationAccessReader` (module-local
  interfaces on purpose: Events and Attendance share one MediatR container in Evently.Api).
- Ticketing: `events.organization_id`, `orders.organization_id`, `promo_codes.organization_id` (unique per org+code).
  **One organizer per cart/order** (`Carts.DifferentOrganizer`, `Orders.MixedOrganizers`) — needed for per-org
  revenue ledger, refunds and later Stripe Connect destination charges. Promo codes only apply to their org's orders.
  Organizer ops scoped: create/list promo codes (ManagePromotions), deactivate (by promo → org), refund (ManageFinance, by payment → order → org).
- Attendance: `events.organization_id`; check-in by code/manual + event statistics scoped by event → org
  (DoorStaff/Manager/Owner can scan; Finance cannot).
- Migrations: Ticketing + Attendance `Organizations_Tenant_Scope`.
- Fixed pre-existing bug: `GET promo-codes` crashed (int discount_type mapped to string DTO).
- Tests: Ticketing IT 66/66 (new `Organizations/OrganizationIsolationTests`), Attendance IT 22/22 (new
  `Organizations/DoorIsolationTests`), Events IT 49/49, Users IT 18/18, distributed IT 3/3, all unit + architecture tests.
- Gotcha: the Bash tool mangles backslashes inside heredocs — write Python helper scripts to a file instead.
  Migration helper: convert to file-scoped namespace + CA1861 pragma, replace `new Guid("000…")` with `Guid.Empty` (S4581).

## Done: app split (server side) — Storefront / Studio / Console
- `Common.Application/Authorization/AppPolicies.cs`: `AppPolicies.Customer` (azp `evently-public-client`, not staff),
  `AppPolicies.Organizer` (azp `evently-studio`, acr>=2, not staff), `AppPolicies.PlatformAdmin` (azp `evently-console`,
  acr>=2, staff). Staff = permission `platform:administer` (Administrator role only). Handler:
  `Common.Infrastructure/Authorization/ClientAppRequirement.cs`. Relax only the azp check in test hosts with
  `Authentication:EnforceClientApps=false` (was `Authentication:Backstage:Enforced`); the staff rule always applies.
- All customer endpoints (carts, orders, payments, tickets, transfer, waiting lists) = Customer; all organizer endpoints =
  Organizer; categories CRUD, `GET /events` (all), `users/{id}/profile` = PlatformAdmin. `BackstagePolicies` deleted.
- Users: Administrator role trimmed to platform permissions (no shopping); dead global organizer permissions removed
  (migration `Platform_Staff_And_Org_Scoped_Permissions`).
- Keycloak: generator `tools/keycloak/configure_apps.py` rewrites `.files/evently-realm-export.json` (idempotent):
  clients `evently-public-client` (5173/3000), `evently-studio` (5174/3001, LoA2 always), `evently-console`
  (5175/3002, LoA2, short sessions); flows "<App> browser" = identify(cookie|forms[LoA1 password, LoA2 OTP]) REQUIRED
  + staff gate CONDITIONAL (deny staff on storefront/studio, deny non-staff on console). The gate runs after the
  cookie too, so an SSO session can't slip into the wrong app. Realm role `administrator` = Evently staff.
  **Reset the Keycloak volume** (`.containers/identity` for compose, `evently-keycloak-data` for Aspire) to re-import.

## Done: multi-tenancy follow-ups
- `OrganizationStatus` + `UnverifiedOrganizationLimits` (3 live events, 500 tickets/event) in Common.Domain.
- Console (Events): `GET console/organizations?status=&search=`, `PUT console/organizations/{id}/verify|suspend|reinstate`
  (suspend needs a reason). `OrganizationStatusChangedIntegrationEvent` → Ticketing replica `ticketing.organizations`
  → add-to-cart and checkout refused while suspended (`Carts.OrganizerSuspended`); sold tickets stay valid at the door.
- Limits enforced on publish and on adding tiers (`OrganizationSalesLimits`).
- Audit log: `Common.Application/Auditing` + `Common.Infrastructure/Auditing` (keyed `IAuditLog`, table `<schema>.audit_log`).
  Every organizer COMMAND is recorded by the access behaviors (Succeeded/Failed/Denied; denied attempts are filed under
  the target's owner org so probing is visible). Staff status changes recorded too. Read: Events
  `GET organizations/{id}/audit-log`, Ticketing `GET organizations/{id}/sales-audit-log` (owners).
- RLS decision: NOT enabled. Pooled connections + legitimate cross-tenant reads (storefront, jobs) would make it opt-in
  per request (set GUC on the same connection) = weak and fragile. Defense is: one enforcement point per module,
  isolation tests per resource type, audit of every organizer command. Revisit if a tenant ever needs a hard DB boundary.
- Tests: Events IT 55, Ticketing IT 69, Attendance 22, Users 18, Common unit 30.

## Done: platform fee + revenue ledger (Ticketing)
- Domain `Ticketing.Domain/Revenue`: `PlatformFeePolicy` (default free until 10 000/yr per org per currency, then
  2% + 0.25 per paid ticket, cap 5%; organizer pays), `PlatformFeeCalculator` (crossing order pays only on its share
  above the threshold; discount spread over items; refunds return gross AND fee pro rata), `RevenueEntry`
  (table `ticketing.revenue_ledger`, one line per order item per sale/refund, unique (source_id, order_item_id)).
- Booking: `OrderPaidDomainEvent` → `RecordSaleCommand`; `PaymentRefunded/PartiallyRefunded` → `RecordRefundCommand`.
  Per-org `pg_advisory_xact_lock` so concurrent sales can't both slip under the free threshold. Config `Ticketing:PlatformFees`
  (validated on start).
- API: `GET organizations/{id}/revenue?year=` (per currency, per event, per day, free allowance left, fee plan),
  `GET organizations/{id}/orders?eventId=&cursor=&limit=` (keyset cursor, buyer, payment id, refundable, fee) — ViewSales;
  `GET console/revenue?year=` (platform earnings per org, staff). Shared `Common.Application/Pagination/KeysetCursor`.
- Money still lands on the platform Stripe account; organizer payouts are manual until Stripe Connect (phase 2).
- Tests: fee calculator unit tests (8), `Revenue/RevenueLedgerTests` (5). Ticketing IT 74/74, Ticketing unit 70/70.

## Done: secure ticket transfer + identity hygiene
- Old one-step `PUT tickets/{id}/transfer {toCustomerId}` REMOVED (anyone with a customer id could receive).
- `TicketTransfer` aggregate (table `ticketing.ticket_transfers`, partial unique index = one open offer per ticket):
  `POST tickets/{id}/transfers {recipientEmail, message}` (holder, verified email, step-up acr 2) → both get an email;
  ticket stays the holder's → `PUT ticket-transfers/{id}/accept` by the recipient signed in with THAT verified email
  → ownership moves + QR code rotates (Attendance follows via TicketTransferred) → both emailed.
  `.../decline` (recipient), `.../cancel` (holder), `GET ticket-transfers` (incoming + outgoing).
  Offers expire after 48h or at the lock (2h before start), whichever first; Quartz `ProcessTransferExpirationsJob`.
  Config `Ticketing:Transfers`.
- Fixed: accounts created on the Keycloak sign-up page were never provisioned (every API call failed).
  `IPermissionService.GetUserPermissionsAsync(IdentityClaims)` now provisions on first call (`ProvisionUserCommand`,
  idempotent; Ticketing forwards claims through `GetUserPermissionsRequest`).
- Fixed: `POST users/register` marked any email as verified. Now unverified + Keycloak `VERIFY_EMAIL`; only the dev
  seeder passes `EmailVerified: true`. Realm `verifyEmail=true`, SMTP → Mailpit.
- Email: `Common.Application/Email/IEmailSender` (SMTP when `Email:Smtp:Host` set, else logged).
  Mailpit in compose (`evently.mailpit:1025`, UI http://localhost:8025) and Aspire.
- Tests: `Tickets/TicketTransferTests` (7). Ticketing IT 78/78.

## Done: discovery (Events) — no offset pagination anywhere on the storefront
- Ticketing publishes `EventTicketsSoldIntegrationEvent` (paid +qty, full refund −qty; deterministic message id) →
  Events `events.event_sales_days` (atomic upsert counter).
- `GET discover?tzOffset=` (anonymous, cached 60s): rails hot (sales last 7d), selling-fast (≥70% sold), weekend (viewer's
  Fri 18:00–Mon), deals (tier compare-at > price), new (published_at), soon. One SQL round trip (`EventCardSql`).
- `GET events/browse?search=&categoryId=&organizer=&from=&to=&deals=&sort=soonest|newest&cursor=&limit=` keyset cursor.
  `events/search` (OFFSET) REMOVED. Suspended organizers are hidden from discovery.
- `GET organizers/{slug}` public organizer profile.
- Users IT helper `KeycloakTestRealm.MarkEmailVerifiedAsync` (public sign-ups start unverified now). `ProvisionUserTests`.
- All backend suites green: Events IT 62, Ticketing IT 78, Attendance IT 22, Users IT 20, distributed 3, unit + arch.

## Done: frontend — three apps (src/Web)
- `vite.config.ts` builds by mode: storefront (default, :5173), `--mode studio` (:5174, root `src/studio`),
  `--mode console` (:5175, root `src/console`); `.env.studio` / `.env.console` set client id + `VITE_OIDC_ACR_VALUES=2`.
  Scripts: `dev`, `dev:studio`, `dev:console`, `build` (all three → `dist/<app>`), `typecheck`, `test`, `e2e`.
  Docker: one Dockerfile, `--build-arg APP=storefront|studio|console`; compose services evently.web (3000),
  evently.studio (3001), evently.console (3002). Aspire runs all three. API CORS: `Cors:AllowedOrigins` in every environment.
- Storefront: Discover page = rails (`GET /discover`) + infinite-scroll browse (cursor, IntersectionObserver);
  new `EventCard` (from-price, discount, going fast, sold out, organizer + verified badge), `EventRail`.
  Event page rewritten: organizer theme (layout Poster/Cinematic/Editorial/Split, typeface, texture, palette as scoped
  CSS vars, `features/catalog/event-theme.tsx`), media gallery with click-to-load YouTube/Vimeo facades + mp4
  (`event-media.tsx`), venue + OSM map (opt-in load) + Google/Apple/Waze directions (`event-venue.tsx`), tiers with
  zone, compare-at, perks/gifts, floor plan; stock from Ticketing `GET events/{id}/availability` (live, 5s cache,
  refetch 15s) — the old page showed CAPACITY as "left". Organizer page `/o/:slug`. Transfers: dialog sends an
  offer by email; `/transfers` inbox (accept/decline/cancel). Tickets page uses new `GET tickets/mine` (holder-based,
  so received tickets show and given-away ones don't).
- Studio (`src/studio`, replaces backstage): org context + switcher (`org-context.tsx`), capability-gated nav/routes,
  status banner (unverified limits / suspended), onboarding (open org), overview, events, event editor
  (`pages/event-editor*`: basics, tiers + perks editor, page design with 6 templates + every control + WCAG contrast
  check + live preview using the storefront theme code, media, venue with Google-Maps-link parsing), door (scanner
  bound to org events), promo codes (org-scoped), sales (revenue dashboard, free allowance, per-event table, orders
  with cursor + refund dialog), team (invite/roles/remove), activity log (events + sales audit merged), settings.
- Console (`src/console`): organizations moderation (verify/suspend with reason/reinstate), platform revenue, categories.

## Done: Keycloak theme, FE tests, Docker + browser verification (2026-11-29)
- Theme (`src/KeycloakTheme`): rewritten to the web's "gig poster" language (ink/paper/volt, Bricolage/Geist/JetBrains
  Mono bundled incl. Vietnamese subsets, ticket notches, hard shadows). `Template.tsx` = poster panel + form card and
  is app-aware by `client_id` (Storefront "Your next night out", Studio volt "Run your own show", Console sky "Staff
  entrance"). Rebuild: `npm run build-keycloak-theme` then copy `dist_keycloak/keycloak-theme-for-kc-all-other-versions.jar`
  to `.files/providers/evently-keycloak-theme.jar` and restart Keycloak.
- FE tests: Vitest (`vitest.config.ts`, 22 tests: contrast/templates, Google-Maps pin parsing, EventCard stickers,
  browse query, theme vars, return-path sanitizing, step-up detection). Playwright `e2e/smoke.spec.ts` (8 = 4 × desktop/
  mobile) against the running stack: `E2E_CHANNEL=chrome npx playwright test` (uses installed Chrome).
- Docker: `.containers` moved to `.containers.bak-20261129` (old data); fresh stack seeds 3 users, 6 categories, a
  VERIFIED demo org. NOTE `.dockerignore` excludes `.env.*`, so the web Dockerfile sets client id/acr per `APP`.
- Verified in the browser: discover rails + browse, themed event page with live stock, cart → order → fake payment →
  saga issues ticket → `/tickets` (`tickets/mine`), ledger row booked (fee 0 under threshold), sales counter updated,
  admin refused on the storefront with the staff message, Studio/Console redirect to their own clients (acr 2).
- Bugs found & fixed during verification:
  * `PermissionAuthorizationPolicyProvider` mutated the shared `AuthorizationOptions` dictionary from concurrent
    requests → corrupted → EVERY authorized request 500 until restart (likely the old "crashes"). Now a static
    `ConcurrentDictionary` cache + regression test.
  * API died on every restart: seeder → `GrantRole` not idempotent (EF tracking conflict) → exception escaped the
    BackgroundService → host stopped. GrantRole is idempotent now and the seeder can never stop the host.
  * Event page showed tier CAPACITY as "N left" (new availability endpoint), tickets page listed by order (received
    tickets missing, given-away still shown) → `tickets/mine`.
- NOT clicked through in the browser (covered by integration tests only): Studio/Console sign-in past the forced OTP
  enrolment, transfer offer (step-up OTP) and accept, refunds from Studio, real Stripe test mode.
- Totals: backend 427 tests green (Events IT 62, Ticketing IT 80, Attendance 22, Users 20, distributed 3, unit +
  architecture), FE Vitest 22, Playwright 8.

## Fixed: Studio/Console sign-in loop (2026-11-29, found by signing in for real)
- **Every LoA 2 request was refused.** JwtBearer maps inbound claims: `acr` arrives as
  `http://schemas.microsoft.com/claims/authnclassreference`, `email` as `ClaimTypes.Email`, `given_name`/`family_name`
  likewise. The step-up check read `"acr"` → never found → 401 step-up on all of Studio, Console, transfers and refunds.
  Provisioning and transfer acceptance read `"email"` → null. All ITs set `StepUp:Enforced=false`, so nothing caught it.
  Fix: `ClaimsPrincipal.FindTokenClaim(jwtName)` (JWT name, then the inbound-map name) used for acr/email/names/azp.
  Regression tests build the principal with a real `JsonWebTokenHandler` (`RealTokenClaimsTests`).
- **Step-up challenge for non-step-up failures.** `StepUpAuthorizationResultHandler` answered ANY failed policy that
  contained a StepUp requirement with 401 `insufficient_user_authentication` (wrong app / not staff too). Now only
  when the StepUp requirement is the sole failure; otherwise 403.
- **SPA redirect loop.** `completeSignIn` cleared the step-up attempt marker, so an unsatisfiable challenge sent the
  app back to Keycloak forever (thousands of requests). Marker kept for its 60 s window, and no redirect when the
  token already carries acr ≥ 2 (`tokenLevel`).
- **Dead end on the Keycloak deny page.** One realm = one SSO session per browser; signed in to Studio as an organizer,
  the Console gate refused before any form. The theme's error page (`login/pages/error`, now owned) has
  "Use a different account" → RP-initiated logout with `post_logout_redirect_uri` = the validated redirect_uri origin.
- Verified in the browser: organizer session → Console deny page → switch account → admin sign-in → OTP enrolment →
  Console organizations / revenue / categories load (200). Test OTP device removed from the admin afterwards.
- **Every Studio sign-in crashed on `/auth/callback`** (blank page, "useOrg must be used inside <OrgProvider>"): the
  callback route was wrapped in Studio's `<Page>`, which reads the org context that only exists after sign-in. Now a
  plain Suspense/ErrorBoundary route; `src/studio/app.test.tsx` renders it (fails on the old route). Verified: member
  sign-in with OTP → callback → `/new` onboarding; sign-out → Keycloak form.
## Done: responsive Studio/Console + a real sample catalog (2026-11-29)
- **Root cause of "broken text" in Studio/Console:** Tailwind v4 scans from the Vite root, and Studio/Console use
  `src/studio` / `src/console` as root, so every class used only in shared components (Button's `inline-flex`,
  inputs, cards) was missing from their CSS — buttons rendered as blocks, labels fell under their icons.
  `src/index.css` now does `@import "tailwindcss" source("..")`; `src/shared/styles.test.ts` guards it.
- Grid items default to `min-width:auto`, so one card or long word widened the page on phones (/events was 438px
  on a 375px screen). Base rule `:where(.grid) > * { min-width: 0 }`; event-page titles scale with `clamp()` +
  hyphenation (one-word "MASTERCLASS" overflowed Split pages). Rail arrows hidden on phones (swipe) — they pushed
  the header off-screen. Playwright `public pages never scroll sideways` runs desktop + mobile.
- Studio: event list title/badge wrap, poster meta stacks in narrow thumbs (and long venue names truncate on
  storefront cards), Overview "Next up" moves actions under the title on phones, stat values fit 4 columns,
  tier summary wraps, org name in the switcher shows 2 lines + verified mark, action columns of promo/orders tables
  are pinned on phones. Console organizations: cards on phones (actions were off-screen in the wide table).
- Swept with iframes at 375/768: 23 storefront routes, 30 Studio route×width combos, no horizontal overflow.
- **Add-media bug:** `EventImage.Id` is set by the domain but EF treated new gallery items as existing rows
  (UPDATE → 0 rows → DbUpdateConcurrencyException), so adding any photo/video in Studio failed. Fixed with
  `ValueGeneratedNever()` + model-only migration `Event_Image_Id_Assigned_By_Domain`; `EventMediaTests` covers it.
- **Card price bug:** the struck-through price came from any tier (MAX compare-at) while "from" was the cheapest
  tier → "from 18, was 36, −50%" on an undiscounted tier. Now the cheapest tier's own compare-at; test added.
- **Sample catalog** (`src/API/Evently.Api/Seeding/SampleCatalog.cs`): 4 users (admin, organizer, promoter,
  member = Manager of the demo org), 3 organizations (Verified / Unverified / Suspended), 21 events. Every event
  has its own layout/typeface/texture/palette/tagline, cover + gallery (Unsplash photos, Pexels mp4 clips for
  Cinematic heroes, YouTube embeds from official channels), map pin, tier descriptions/zones/compare-at/max per
  order/colours and perks with images. All 64 photos + 4 clips checked to load. Not seeded: orders/sales (need the
  Ticketing payment flow), so Studio sales pages and Console revenue start empty.
- Local data reset again (`.containers` rebuilt from the seed; the earlier copy is `.containers.bak-20261129-1337`).

## Done: dev-only sample orders (2026-11-29)
- **All sample data is development-only, three locks each:** hosted services are registered only when
  `Environment.IsDevelopment()` (both API hosts), each seeder re-checks the environment and `SampleData:Enabled`
  (true only in `appsettings.Development.json`, false in `appsettings.json`), and the order seeder also needs the
  fake payment gateway (`IPaymentSimulator` exists only for it). Test factories force `SampleData:Enabled=false`
  (TicketingWebAppFactory added). The realm export holds no demo users; `HasData` is only roles/permissions.
- Evently.Api seeds 10 fans (`*@fans.evently.local`, password Evently123!).
- `src/API/Evently.Ticketing.Api/Seeding/SampleOrdersSeeder.cs`: waits for the catalog/fans/org statuses to
  replicate, then places deterministic orders through the real flow (cart → order → payment session → simulated
  card → reconcile; refunds via `RefundPaymentCommand` as the organizer). Result on a fresh stack: 46 paid, 2
  refunded, 4 awaiting payment, 4 declined; 106 tickets; demo org gross 13,452 USD (crosses the 10k free
  allowance, fees 74.25); suspended org excluded. Ledger, saga, fees and storefront sales counters all update.
  All orders are dated "now" (no backdating across modules).
- Studio Sales fixes found with real data: daily-gross bars never rendered (percentage height inside an
  auto-height column) → fixed + always a 30-day window with quiet days (`sales-chart.ts`, test); money stats no
  longer wrap mid-number.

## Done: seller of record — phase 1 (2026-11-29)
Model: the organization is the **seller of record**; Evently is the marketplace that collects payment on the
seller's behalf and earns only its fee. Platform company in Vietnam. Not legal advice: Decree 117/2025 withholding,
the SBV payment-intermediary licence question and the agreement text need review by VN counsel/tax advisor.
- **Events**: `SellerProfile` (Individual/Business, legal name, ISO country, tax ID — required for businesses,
  VAT-registered sellers and every VN seller — address, billing email, VAT flag) owned by `Organization`; versioned
  `SellerAgreement.CurrentVersion` ("2026-11-29") accepted by an owner with user/time/IP as evidence
  (`AcceptSellerAgreementCommand`, owners only; profile = ManageFinance). `CanSellPaidTickets` = profile + current
  version. Publishing an event with paid tiers fails `Organizations.SellerNotReady` otherwise. Migration
  `Seller_Profile_And_Agreement`. Endpoints `GET/PUT organizations/{id}/seller`, `POST …/seller/agreement`.
  `OrganizationResponse.CanSellPaidTickets` added.
- **Ticketing**: `ticketing.sellers` replica (LWW) from `OrganizationSellerChangedIntegrationEvent`; cart and order
  creation refuse paid tiers while the seller isn't ready (`Carts.SellerNotReady`). Migration `Sellers_Replica`.
  Evently's own identity from `Ticketing:Platform` (dev placeholder in modules.ticketing.Development.json, empty in
  base config — set it per environment).
- **Documents** (`Application/Statements`): fan receipt `GET orders/{id}/receipt` (buyer only; "Sold by" the seller,
  Evently as marketplace, receipt number `EV-yyyy-…`); seller annual statement `GET organizations/{id}/statements`;
  ledger CSV `GET organizations/{id}/ledger.csv?year&month`; Console monthly fee statement
  `GET console/fee-statements` + `.csv` (per seller with legal details = basis for Evently's fee e-invoices). CSV is
  UTF-8 BOM, invariant numbers, ISO UTC dates, formula-injection safe.
- **UI**: Studio "Legal & tax" page (form + agreement, banner until ready), Sales → "Statements & exports",
  printable `/statements/:year`; Console revenue → Fee statement + CSV; Storefront order → Receipt (printable).
  Chrome hidden in print.
- Seeder: each sample org has a fictional seller (DE business, DE individual, VN business) and accepts the agreement
  before publishing; the order seeder waits for the seller replica.
- Tests: Events domain 18 (SellerProfile), Events IT `SellerOfRecordTests` (3), Ticketing IT
  `Statements/SellerOfRecordTests` (3). Helpers make test orgs ready sellers by default.
- Verified in the browser: receipt as a fan, Legal & tax + annual statement + ledger CSV as the organizer, fee
  statement as staff.
- Found, not fixed: Ticketing does not enforce a tier's max-per-order (seeded order of 3 Executive passes, limit 2);
  `CreateTicketType` rejects price 0, so free tiers don't exist yet.
- Phase 2 (needs the payment-entity decision): marketplace payouts via a licensed PSP (Stripe Connect needs a
  non-VN entity; or a VN PSP with split payments), allowed seller countries. Phase 3: e-invoice provider
  integration, Decree 117 withholding report + withholding certificates.

- Note for testers: one realm = one Keycloak session per browser. Signed in as the organizer, the Console shows the
  staff-only page; use "Use a different account" (or a private window per app).

## Done: batch 1 — B1 bugs + A1 seller-of-record hardening (2026-11-29)
- **B1.1 max per order** is enforced in Ticketing: `TicketType.MaxPerOrder` (default 10) replicated from Events
  (`TicketTypeModel.MaxPerOrder` on publish, `TicketTypeOrderLimitChangedIntegrationEvent` on edit). Cart add counts
  what's already in the cart; CreateOrder re-checks per tier → `TicketTypes.MaxPerOrderExceeded`. NB: the locked
  read in `TicketTypeRepository.GetWithLockAsync` lists columns by hand; add new columns there too.
- **B1.2 free tiers**: price ≥ 0 in both modules' validators. Free tiers need no seller profile; a zero-total order
  skips the gateway and is Paid immediately. Studio shows "Free".
- **A1.1 frozen parties**: `orders.seller_snapshot` (jsonb, `DocumentParties`: seller + marketplace + time zone +
  frozen-at) written once at CreateOrder. The receipt reads it (falls back to the live seller for older orders);
  statements and the fee statement use the latest snapshot in the period.
- **A1.2 owner-only identity**: entity type, legal name, country, tax ID and VAT flag can only be set or changed by an
  owner (`Organizations.SellerIdentityOwnersOnly`); changing them clears the acceptance (paid sales pause until
  re-accepted). Finance can still fix address, billing email and time zone. Renaming the organization re-publishes
  the seller (trading name on documents).
- **A1.3** Ticketing keeps `accepted_agreement_version` instead of a `can_sell_paid_tickets` flag and compares it
  with `SellerAgreementVersion.Current` (Common.Domain), so a new agreement version stops sales everywhere at once.
- **A1.4 evidence**: `events.organization_seller_agreements` — one row per acceptance: version, SHA-256 of the exact
  text, user, time, client IP, user agent, seller snapshot. Append-only by DB trigger (UPDATE/DELETE raise). The
  agreement text now lives on the server (`SellerAgreement.Clauses`, `GET seller-agreement`); the client must quote
  version + hash or the acceptance is refused. Real client IPs: `UseForwardedHeaders` in Api, Ticketing and Gateway,
  trusting only `ForwardedHeaders:KnownNetworks/KnownProxies` (dev: private Docker ranges). **Prod TODO**: set the
  real proxy ranges, and revoke TRUNCATE on that table from the app's DB role (row triggers don't fire on TRUNCATE;
  the test reset relies on that).
- **A1.5** receipts only for Paid/Refunded orders (`Orders.ReceiptNotIssued`, 409; the storefront shows "No receipt
  yet"); ledger.csv is streamed (`QueryUnbufferedAsync`, no row cap) with `occurred_at_local` + `time_zone`;
  statement months are cut in the seller's zone (`SellerProfile.TimeZone`, default by country, VN →
  Asia/Ho_Chi_Minh), Evently's fee statement in `Ticketing:Platform:TimeZone` (Asia/Ho_Chi_Minh).
- Migrations: Events `Seller_Agreement_History_And_Time_Zone` (backfills zones by country, installs the trigger);
  Ticketing `Seller_Version_Order_Snapshot_Order_Limit` (carries old `can_sell_paid_tickets` over as version
  2026-11-29, then drops it).
- UI: Studio Legal & tax renders the server agreement + hash, time-zone picker, identity fields locked for
  non-owners, warning when a change will void the acceptance; statement/receipt/fee statement show the zone.
- Tests added: domain (Finance vs owner, time-zone defaults, hash), Events IT (hash mismatch refused, history row +
  trigger, identity change resets, address change keeps), Ticketing IT (snapshot frozen, no receipt when pending,
  per-order limit across cart adds, free tickets need no seller and are Paid).
- Next per roadmap: batch 2 = A2 (BYOPG) + A3 (safe harbor); batch 3 = B3 (CI/CD + rate limiting), then B2.

## Done: batch 2 — A2 BYOPG + A3 safe harbor (2026-11-29)
- **A2 BYOPG (Bring Your Own Payment Gateway)**:
  - Domain & vault (`Ticketing`): `PaymentConnection` aggregate (`PendingVerification`, `Active`, `NeedsAction`, `Disabled`), `PaymentConnectionProvider` (`Stripe`, `PayOs`, `Fake`, `VnPay`), `PaymentConnectionMode` (`Test`, `Live`), normalized ISO currencies, cooldown window (`ConnectionChangeCooldownHours`), and 24-hour dual-secret webhook rotation overlap (`PreviousWebhookSecretEncrypted` + `PreviousWebhookSecretExpiresAtUtc`). `AesGcmEnvelopeCredentialVault` encrypts JSON payloads with per-record 256-bit DEKs wrapped by the external KEK (`Ticketing:Payments:Vault:MasterKeyBase64`) and binds AAD to `organizationId:connectionId:provider`.
  - Resolvers & gateways: `IPaymentGatewayResolver` resolves the active organization gateway or falls back to the platform gateway when `Ticketing:Payments:RequireOrganizerConnection` is `false`. Added `StripeDirectGateway`, `PayOsPaymentGateway` (hardcoded `https://api-merchant.payos.vn/` host against SSRF, VND VietQR checkout URL/QR, canonical HMAC-SHA256 webhook verification with dual-checksum overlap), `FakeOrganizationGateway` (`degrade_*` runtime key-revocation simulation, 5-minute replay protection), and `ConnectionCircuitBreaker` (`GatewayAuthenticationException` immediately marks `NeedsAction`; transient transport failures open a per-connection 60s circuit).
  - Endpoints & routing: `PaymentConnectionEndpoints` (`GET/POST /organizations/{orgId}/payment-connections`, `/rotate`, `/verify`, `/disable`) and anonymous `ConnectionWebhookEndpoint` (`POST /payments/webhooks/{provider}/{connectionId}` + YARP route in `Evently.Gateway`). `StartPaymentCommandHandler` returns `CheckoutUrl` and `QrCodeData`, and `GetOrderReceiptQueryHandler` includes `PaymentProvider` + `DirectToSeller`.
  - Independent platform fee billing: `SellerFeeAccount` + append-only `FeeSettlement` (`MonthlyInvoice` with 14-day grace period for verified sellers vs `PrepaidCredits` for unverified sellers). Unpaid/overdue accounts block `AddItemToCart` (`CartErrors.OrganizerBillingBlocked`) and `CreateOrder`. Staff/organizer endpoints live under `/organizations/{orgId}/fee-accounts` and `/platform/revenue/fee-accounts`.
- **A3 Safe Harbor (Notice-and-Takedown + Compliance Trail)**:
  - Pre-publish screening & attestation (`Events`): `EventContentScreener` blocks prohibited phrases and shortened redirect URLs and flags high-risk listings (`FlaggedForReview`); `EventPublishAttestation` records per-publish clickwrap acceptance against server-owned `EventPublishAttestationPolicy` clauses (version, SHA-256 hash, optional permit reference, IP, User-Agent).
  - Append-only history & legal hold: `EventRevision` snapshots every publish and published mutation (`Published`, `UpdatedDetails`, `UpdatedVenue`, `Rescheduled`, `UpdatedAppearance`, `AddedMedia`, `RemovedImage`, `TakenDown`). PostgreSQL `BEFORE UPDATE OR DELETE` row triggers protect `events.event_revisions` and `events.event_publish_attestations` (`TRUNCATE` in test resets). `EventStatus.TakenDown` sets `LegalHold = true`, blocks all mutations (`Events.UnderLegalHold`), returns HTTP `410` + `X-Robots-Tag: noindex`, and propagates `EventTakenDownIntegrationEvent` to `Ticketing` to freeze cart/order sales, cancel pending ticket transfers, and email paid buyers with Seller of Record contact details.
  - Moderation & blacklist: public `POST /events/{id}/reports` creates reference-numbered `ModerationReport` tickets; Console endpoints (`/platform/moderation/queue`, `/dismiss`, `/takedown`, `/clear-flag`, `/blocked-identities`, `/evidence`) manage takedowns, SHA-256 normalized `BlockedIdentity` enforcement on org creation/seller updates, and full legal evidence bundle JSON export.
- **Migrations**: `Events` `Safe_Harbor_Revisions_Attestations_Moderation`; `Ticketing` `Byopg_Connections_Fee_Accounts_And_Takedown`.
- **UI (`src/Web`)**: Studio **Payments** tab (`payments.page.tsx`) + publish compliance modal in `event-editor.page.tsx`; Storefront BYOPG Stripe key + PayOS QR checkout (`payment-panel.tsx`), HTTP 410 takedown notice (`event-detail.page.tsx`), Direct-to-Seller receipt note (`receipt.page.tsx`); Console **Moderation** queue, blacklist manager, evidence bundle modal (`moderation.page.tsx`), and fee account settlement controls (`revenue.page.tsx`).
- **Verified**: `dotnet build Evently.sln -v q` (0 warnings, 0 errors); `Events.ArchitectureTests` (30), `Ticketing.ArchitectureTests` (30), `Events.Domain.UnitTests` (24), `Ticketing.Domain.UnitTests` (76), `Ticketing.Saga.UnitTests` (10), `Events.IntegrationTests` (73), `Ticketing.IntegrationTests` (93); Web `tsc -p tsconfig.app.json --noEmit`, `vitest run` (7 files, 29 tests), and `npm run build` (`storefront`, `studio`, `console`).

## Fixed: batch 2 review (2026-11-29)
Review of the batch 2 work found money and evidence holes; all fixed:
- **Fee credits**: organizers could add prepaid credits / clear fee debt without paying. Top-ups are now staff-only
  (`POST console/organizations/{id}/fee-credits`, Console "Add credits"); Studio only shows balances and how to pay.
- **Vault key**: outside Development a missing `Ticketing:Payments:Vault:MasterKeyBase64` fails startup validation and
  the vault refuses to use its built-in (public) development key.
- **PayOS refunds**: `IPaymentGateway.SupportsRefunds` (false for PayOS). Refunds on such payments no longer pretend to
  succeed: the seller gets a "manual refund required" email with buyer and amount, the buyer is told the seller pays
  it back by bank transfer.
- **PayOS order codes** are random (53-bit) instead of derived from the time-ordered order id; payment references are
  unique per connection (`ix_payments_payment_connection_id_transaction_reference`, NULLS NOT DISTINCT, filtered to
  non-null) and connection webhooks only reconcile payments of their own connection.
- **Gateway changes**: the cooldown counts every connection made within it (disable + reconnect no longer skips it);
  rotation must keep the same merchant account (`PaymentConnections.MerchantChanged`); the fake provider can only be
  connected where the fake gateway exists (Development). Studio sessions already require MFA; a "recent sign-in"
  (max_age) check for payout changes is still a TODO.
- **Publishing declaration** is mandatory (`Events.AttestationRequired`); the seeder and tests send it.
- **Review hold**: screening-flagged listings are published but `SalesHeldForReview` in Ticketing (cart/order refuse
  `EventUnderReview`) until staff clear the flag (`EventReviewClearedIntegrationEvent`).
- **Takedown** now closes checkouts in progress (release + gateway cancel), refunds paid orders through their own
  gateway (manual-refund path for PayOS), sends the buyer notice once (redelivery repeats only the idempotent money
  steps) and keeps going when one email fails. It does not raise the event-cancel saga events.
- Migration: Ticketing `Payment_Reference_Per_Connection_And_Review_Hold`. Tests: `ByopgHardeningTests` (cooldown,
  rotation, webhook scoping, takedown, review hold), vault refuses dev key in Production, publish without declaration.
- Rate limiting for the anonymous report endpoint: done (see "Done: security hardening batch", 2026-12-02).

## Done: easier payouts and growth-based sales limits (2026-11-30)
- **Stripe Connect** replaces pasted Stripe keys (`PaymentConnectionProvider.StripeConnect`, key `stripe-connect`):
  "Connect with Stripe" creates a Standard account, Stripe's own onboarding collects identity and bank details, and
  Evently stores only the `acct_…` id (`payment_connections.external_account_id`). Payments are direct charges with
  the platform key on that account; Evently's fee is quoted when the order is placed (`PlatformFeeQuote`,
  `payments.platform_fee_collected`) and split off as the application fee, so nothing is invoiced; any difference
  with the booked fee goes to the fee account; refunds return the fee pro rata (`refund_application_fee`). Studio
  comes back to `/payments?stripe=return|refresh&connection=…` (`RefreshStripeConnectCommand`); the Connect webhook
  (`POST payments/webhooks/stripe-connect`, `StripeConnect:WebhookSecret`) handles `account.updated` and payment
  events by account. Creating connections from Stripe keys is refused (`PaymentConnections.UseStripeConnect`).
  Development uses `FakeConnectedAccountOnboarding` (onboarding completes at once, charges via the fake gateway).
  Storefront binds Stripe.js to the seller's account (`PaymentSessionResponse.StripeAccountId`).
  Stripe does not open accounts for businesses registered in Vietnam: Vietnamese sellers use PayOS.
- **PayOS setup** is a three-step wizard; after the keys are checked Evently registers its webhook itself
  (`POST /confirm-webhook`), so nothing is copied by hand, and shows where the money lands
  (`payout_destination`, e.g. bank · holder · ****6789). If registration fails the card shows the URL to paste.
- **Sales limits** count money, not tickets: free tiers never count; paid face value per event is capped per level
  (`SalesLevel` Starter ≈ USD 2,000 / VND 50M per event, 3 live events; Established ×5 and 5 live events after one
  completed paid event, automatically; Verified unlimited). Price increases count too. `GET organizations/{id}/
  sales-allowance` feeds a counter under the tier form (suggests a quantity that fits, no failed save) and a plan
  card on Overview/Settings; owners can "Get verified" (`POST organizations/{id}/verification-request`), and the
  Console organization list shows requests first. Errors `Organizations.LiveEventLimit` / `PaidValueLimit` replace
  the unverified capacity errors.
- Migrations: Events `Organization_Verification_Request`; Ticketing `Stripe_Connect_And_Payout_Destination`.
  Tests: `StripeConnectTests`, new limit tests in `OrganizationLifecycleTests`.
- Not done: paying Evently's PayOS fees by VietQR from Studio (needs Evently's own PayOS channel); the vault KEK in a
  KMS (needs the cloud choice, batch 3); a waitlist (tier quantities cannot grow after publishing yet).

## Done: AI agent accounts for development (2026-12-02)
- The development seeder creates `ai.organizer@evently.local` (Studio, owns the empty **AI Sandbox** organization with a
  ready seller of record) and `ai.admin@evently.local` (Console). Studio refuses Evently staff, so they are two accounts.
- Both are enrolled with a fixed authenticator secret (`AiOtpSecret` in `DemoCredentials`), so an agent can pass the
  always-on second factor by computing a TOTP instead of sharing the developer's device. `RegisterUserCommand` and
  `UserModel` gained an optional `OtpSecret` (seeder only, like `EmailVerified`); the identity service sends it to
  Keycloak as an `otp` credential. The public register endpoint never sets it.
- The organization is seeded independently of the catalog (every start, only when missing).
- The accounts are dedicated to any AI agent doing local development and exist only when `SampleData:AiAgentAccounts=true`
  (default off). Only docker-compose (`AI_AGENT_ACCOUNTS`, default true), Aspire and the `Evently.Api` launch settings
  enable it, so a shared or demo host never carries accounts with public credentials.
- Test: `RegisterUserTests.Seeder_ShouldEnrollAKnownAuthenticator_WhenAnOtpSecretIsGiven` (real Keycloak container).
- Found while verifying: the unverified sample organizers' tiers exceeded the new starter plan (about USD 2,000 of paid
  tickets per event), so three sample events could not be published. Their tier quantities are smaller now. The Studio
  banner and the Console description still said "500 tickets each" (old rule); both describe the plan now.
- The module-extract migrations (Organizations, Payments) do not carry organization data over: upgrading an existing
  development database leaves organizations in the Events replica tables only. Recreate the development database
  (`scripts/reset-dev`, or drop the `evently` database) when moving across them.

## Done: agent instructions, rules and skills (2026-12-02)
- The six scaffolding skills under `.github/skills` were removed (outdated: four modules, no security guidance). `.claude/`
  now holds `CLAUDE.md`, always-on and path-scoped `rules/`, and seven skills: `secure-dev-workflow`, `threat-model`,
  `security-audit`, `architecture-guard`, `test-strategy`, `safe-migrations`, `local-dev-env`.
- Design principle: the repository is public, so every change must stay safe against an attacker who knows all the code.
  Deny by default, fail closed on unsafe configuration, tenant isolation with `404`, server-side truth for money and tickets,
  tests for abuse cases, reviewed dependencies, no usable secret in git.
- CI security gates and the shared rate limiter followed the same day (see "Done: security hardening batch").

## Done: security hardening batch (2026-12-02)
- **Rate limiting and anti-DDoS** (`src/Common/Evently.Common.Security`, new framework-only project referenced by the four
  hosts): per-client (IPv6 /64) and per-user sliding windows, named policies (`sensitive`, `checkout`, `webhook`, `export`;
  30 endpoints in 20 files carry them), per-client concurrency cap, global load shedding (`503`), escalating bounded
  penalty box, Kestrel limits (slowloris min data rate, header/body/connection caps), request timeouts, `429`/`503`
  ProblemDetails with `Retry-After`. Trusted forwarded headers only (`AddTrustedForwardedHeaders`); fails closed at startup
  outside Development without trusted proxies. The gateway runs as `Role=Edge`. Tests: `Evently.Common.Security.UnitTests`
  (32). Volumetric DDoS still needs a CDN/WAF in front (README).
- **Headers and CSP**: API/gateway `SecurityHeadersMiddleware`; web nginx templates with a CSP without inline scripts
  (theme bootstrap moved to `public/theme-init.js`), `connect-src` generated from the build args, HSTS, COOP, `limit_req`.
  Checked in the browser (Storefront, event page, Studio and Console sign-in redirect): no CSP violations.
- **Keycloak**: password policy `length(10) and digits(1) and lowerCase(1) and upperCase(1) and notUsername and notEmail`,
  brute-force `failureFactor` 5, the confidential client is service-account only; `KeyCloakOptionsValidator` refuses the
  repository's client secret, short secrets and plain HTTP outside Development. The API register validator matches (10..128
  characters, length caps on email and names). Applied to the live local realm through the admin API (the import does not
  overwrite an existing realm).
- **Demo staff account**: `admin@evently.local` is created only with `SampleData:StaffAccounts=true` (compose
  `DEMO_STAFF_ACCOUNT`, default true; Aspire and launch settings set it). `SampleDataFlags` centralizes the Development +
  opt-in rule and is tested.
- **Recent sign-in**: `StepUpPolicies.RecentSensitiveAction` (acr >= 2 and `auth_time` within 15 minutes, RFC 9470
  `max_age`) on payment connections, Stripe Connect, refunds, seller details, member invite/role/remove, organization
  suspend/reinstate, blocked identities, takedown, fee credits and settlements. The challenge carries `acr_values` and
  `max_age`; the web client re-authenticates with `max_age`. Tests: `RecentAuthenticationTests`, `session.test.ts`.
- **CI and supply chain**: least-privilege workflows with pinned actions, CodeQL, dependency review, gitleaks
  (`.gitleaks.toml`, narrow line-level allowlist; history scans clean), Dependabot. Dependencies: unused npm packages
  removed (zod, react-hook-form, @hookform/resolvers), react-router and MongoDB.Driver updated, Testcontainers 4.17;
  `npm audit --omit=dev` and `dotnet list package --vulnerable --include-transitive` report nothing.
- Not done: production gateway routes live outside the repository, so each needs `RateLimiterPolicy`; Keycloak realm
  hardening beyond this (events, hostname, TLS, a real admin credential) is part of the production checklist; `auth_time`
  comes from Keycloak's built-in `basic` client scope (present on the live realm and on the freshly imported staff realm).

## Done: test containers and agent instructions (2026-12-12, 2026-12-17)
- 2026-12-12: the integration-test factories use the Testcontainers 4.17 API (`new XBuilder("image")`, `DisposeAsync`).
- 2026-12-17: `AGENTS.md` and `.agents/skills/*` mirror `.claude/` for agents other than Claude. Their references point to
  `.claude/...` (they named a folder that does not exist until 2026-12-22).

## Done: Console split from the marketplace, and defence against a stolen staff account (2026-12-22)
Design, threat model and operation: `docs/console-isolation.md`.
- **Own realm and host**: realm `evently-staff`, host `src/API/Evently.Console.Api` (port 5008, bound to 127.0.0.1 in compose,
  never behind the gateway), audience `evently-console-api`. Staff routes implement `IConsoleEndpoint`; each host registers
  modules with its `HostSurface`, so marketplace hosts map no `console/*` route. The database stays shared (own schema
  `console`, migration `Create_ConsoleSecurity`).
- **Personal data**: masked by default; reveal and export need a recent second factor, a reason and quota, export also a
  second member of staff; append-only `console.security_log`; immediate account lock; alerts by email; network allowlist;
  startup validation. Console page **Security**.
- Both realm exports come from `infra/keycloak/scripts/configure_apps.py`.
- Demo and AI account constants moved to `src/API/Evently.Api/Seeding/DemoCredentials.cs`; `ai.admin@` lives in the staff realm.
- Fixed on the way: a token of another client answered `500` instead of `401`; Console texts showed `{time}` literally (a test
  now checks the placeholders of every language); the staff realm reused ids an existing `evently` realm still holds, which
  kept Keycloak from starting (all staff ids are its own now, rehearsed on a copy of real Keycloak data).

## Done: event page setups and sections (2026-12-22)
- **Sections** (`EventContentBlock`, column `events.events.content_blocks` jsonb, migration `Event_Page_Content_Blocks`):
  13 kinds, 4 arrangements, 4 backgrounds, at most 16 per page and 40 entries each. `PUT /events/{id}/content-blocks` replaces
  them; texts, images and links are validated and screened, also on published events, and recorded as a revision. Public
  reads carry no hidden section.
- **Quick setup** (`apps/studio/shared/event-kits.ts`): 12 types of event, each a look plus sections; offered when creating an
  event and in the editor. Written content survives a change of setup. Three new looks: stadium, charity, carnival.
- **Editor** (`content-section.tsx`): native drag and drop plus buttons for the keyboard, pasted lists, suggested entry rules
  and starter questions (not public until answered), live preview with the renderer of the Storefront
  (`shared/events/content-blocks.tsx`). No new npm package.
- Page palettes mix in oklab (oklch gave neutral pages a pink tint).
- `System.Text.Json` and `YamlDotNet` are raised to patched versions in the AppHost (transitive packages of Aspire 13.6.5).

### Verified on 2026-12-22
- `dotnet build`: 0 warnings. `dotnet test`: 753 passed (439 unit and architecture, 314 integration), none skipped.
  `npm run typecheck` clean, vitest 60, Playwright smoke 10 (desktop and mobile, `E2E_CHANNEL=chrome`).
- `npm audit --omit=dev` and `dotnet list package --vulnerable --include-transitive` (AppHost, after the update) report
  nothing; gitleaks finds nothing in the files of the working tree.
- Migrations and the realm import were rehearsed on copies of a stack with data (row counts unchanged), then applied to it.
- Browser, with the AI accounts: Studio setup, sections, reorder by drag and by keyboard, change of setup, English and
  Vietnamese, phone width; all section kinds on the Storefront in light and dark. Console: masked data, reveal with a reason,
  export refused without a reason and without approval, own request cannot be approved, `security_log` refuses `DELETE`.
- Recent sign-in on the running stack: 16 minutes after signing in to Studio a sensitive call answers `401` with
  `max_age="900"` and the app leads to Keycloak; with a shortened `max_age` both Studio and the Console ask for the password
  and the code again and return to the page.
- Covered by integration tests only, not in the browser: approval by a second member of staff, the export itself, account lock.

### Upgrading an existing local stack
- The next start imports `evently-staff` beside the existing realm and applies both additive migrations. Staff sign in to the
  Console with an account of the new realm and enroll their authenticator again.
- The old realm keeps its former `evently-console` client and staff accounts. They open nothing any more and can be removed by hand.

## Done: lighter Docker stack (2026-12-22)
- **Build once**: the five .NET Dockerfiles share one identical `build` stage (`src/API/Hosts.slnf`, NuGet cache mount), and the
  three web images share `npm ci` and the type check. `dotnet publish --no-build` no longer compiles a second time. Analyzers
  still run. The recipes differ only in the host name: change all of them together.
- **Context allowlist** (`.dockerignore`): only `src/API`, `src/Common`, `src/Modules`, `Evently.ServiceDefaults` and the build
  settings enter the .NET build, so docs, tests and web changes do not rebuild it. A new top-level source folder must be added.
- **Web**: assets are compressed at build time and served with `gzip_static`.
- **Running**: Mongo cache 256 MB, Keycloak heap 512 MB, a smaller Seq cache, at most 5000 traces in Jaeger, workstation GC,
  logs rotate at 3 x 10 MB. Health checks poll fast while starting and slowly afterwards.
- **Name**: the mail container is `evently.mailpit` (compose, both realm exports, Aspire network alias). The alias `mailpit`
  stays for realms that were imported before.
- Measured on one developer machine: rebuild after a change in `Common` 703 s before, 165 s after; nothing changed 7 s; CPU of
  the idle stack 46 s before, 27 s after (per 40 s); first load of the Storefront 824 KB before, 235 KB after. Images of the
  APIs keep their size (the base image is most of it).
- Start time is not shown to be better: the comparison ran while the machine was busy with other programs (51 s before, 71 to
  83 s after). Keycloak decides it, and under the same load it starts as fast with the smaller heap as with the default.
- `docker compose up` recreates containers: logs in Seq and mail in Mailpit are not in a volume and start empty.

## Done: defence against a stolen organizer or customer account (2026-12-22)
Convenience first: fans get no extra code to type, and organizers sign in again only for the few actions a thief would want.

| Threat (attacker has the password or an open session) | Control | Test |
|---|---|---|
| Enrolls their own second factor on an account that already has one | Keycloak extension (`infra/keycloak/extension`) | `AccountTakeoverTests` |
| Reads the mailbox and replaces the second factor through "Forgot password" | Realm flow `Account recovery`: an account with an authenticator gives its current code first | `AccountTakeoverTests` |
| Changes password, second factor or team unnoticed | Emails to the account, to every owner and to the old billing address | `AccountTakeoverTests`, `OwnerProtectionTests` |
| Redirects ticket money to their own gateway | A gateway with another merchant account starts after 24 h; any owner can disable it before | `PaymentConnectionTests`, `EventTakedownAndReviewTests` |
| Throws the other owners out | Removing or demoting an owner takes 24 h; any owner can cancel | `OwnerExitTests` |
| Cancels events, changes prices, issues large discounts | Sign-in within the last 15 minutes (`RecentSensitiveAction`; discounts of 50 % or a fixed amount) | `RecentSignInTests`, `RecentSignInEndpointTests`, `RevenueLedgerTests` |
| Copies the list of buyers | Emails are masked; each reveal needs a recent sign-in and is logged | `RevenueLedgerTests` |
| Copies tickets from a stolen customer account | The code is served from 24 h before the start (`Ticketing:TicketCodes:ShowHoursBeforeStart`) | `StockAndWalletTests`, `ticket-pass.test.tsx` |
| Keeps using a stolen customer session | Profile, "Lock my account": ends sessions, removes the password, emails a link for a new one | `SecureAccountTests`, `secure-account.test.tsx` |

- Accepted: an access token that was already issued stays valid for at most 5 minutes after a lock. The first gateway of an
  organization that never received a payment starts at once.
- Migrations (additive): Payments `Connection_Active_From`, Ticketing `Payment_Connection_Active_From`, Organizations
  `Owner_Exit_Waiting_Period`. Rehearsed on a copy with data, row counts unchanged.
- **Keycloak**: `evently-keycloak-extension.jar` is built by `infra/keycloak/scripts/build_extension.py` and mounted like the
  theme. A realm that already exists does not re-import: change it by hand or import again.
- **Every deployment must fix the public address of Keycloak** (`KC_HOSTNAME`; the local stacks also set
  `KC_HOSTNAME_BACKCHANNEL_DYNAMIC`). Otherwise the links in emails requested by an API carry the internal host name
  (`IdentityHostNameTests`).
- Lost phone: there is no self-service way back into an account with an authenticator. Staff remove the device in Keycloak
  after checking who is asking.
- Checked on the running stack with the AI organizer: ticket code hidden at 72 h and shown at 5 h, masked buyer email, alert
  emails, sensitive actions refused 16 minutes after the sign-in, "Lock my account" and the way back through both emails.
  The 24 h waits for a second gateway and for an owner's exit are covered by integration tests only.
- Fixed on the way: the payment routes of the gateway had a lower priority than the catch-all route and answered `404`
  (`GatewayRouteTests`).

## Done: design showcase in the sample data (2026-12-22)
- `SampleShowcase.cs`: 12 organizations with 3 events each. No two events share a combination of layout, typeface, texture,
  surface, corners, ornament and headline; every layout, typeface, texture, surface and kind of section appears.
- The seeder adds missing showcase organizations by slug, also to a database that already has data, and changes nothing else.
  To get one again, delete that organization.
- The hero of an event page no longer prints the title a second time on top of the photo, and a long word in a title shrinks
  to its column instead of breaking (`event-detail.test.tsx`).

## Done: .NET 11 and current packages (2026-12-23)
- .NET 11 (SDK 11.0.101) with ASP.NET Core and EF Core 11, Aspire 17, Quartz 4; React 19.3, React Router 8, Vite 8, Vitest 5,
  TypeScript 7; Node 26 and nginx 1.30 in the images and in CI. `dotnet ef` needs tool version 11.
- Held back on purpose: MassTransit 8, MediatR 12 and FluentAssertions 7 are the last versions under a free license; newer
  majors need a commercial one. Postgres, MongoDB, Redis, RabbitMQ and Keycloak keep their versions (a new major needs a
  data migration). xunit stays on 2.
- Recurring jobs are registered with `AddRecurringJob<TJob>(...)` (`Common.Infrastructure/Scheduling`); the `Configure*Job`
  classes are gone. Jobs pass the shutdown token on (`PublicHostTests` checks jobs and intervals).
- Behavior changes: CORS uses the `Cors:AllowedOrigins` list in Development too (it allowed any origin). Outside Development
  a host with `Email:Smtp:Host` starts only with `Email:Smtp:EnableSsl=true` (`SmtpOptionsValidatorTests`).
- Aspire 17 never starts a resource that uses a parameter without a value, so the AppHost declares the Stripe parameters only
  when `payments-provider` is `Stripe`. The project now has a `UserSecretsId`, which `dotnet user-secrets` needs.
- Pinned until their parents ask for them: `Microsoft.Bcl.Cryptography` 11.0.1, `YamlDotNet` 18.1.2 (security fixes).
- No schema change: every `DbContext` matches its last migration.

## Fixed: paid checkout with the default Compose and Aspire settings (2026-12-23)
- `PAYMENTS_PROVIDER=Fake` (also `Stripe`) reached Payments as written, was stored that way and then never matched the gateway
  key `fake`: every paid order through the platform gateway could not be paid.
- Payments turns the provider into its key before storing it and refuses one that does not exist (`PaymentProviders`).
  Ticketing accepts `Fake` or `Stripe` in any letter case and refuses anything else at startup.
- Tests: `PaymentFlowTests`, `TicketingPaymentsOptionsTests`; the Ticketing test host now uses the Compose spelling.
- No data change: the rows stored as `Fake` never had a gateway session, so no money moved. Their orders expire as usual.

## Done: one currency per event (2026-12-23)

- `Common.Domain/Money/Currencies.cs` is the allowlist: 20 currencies with their decimals and lowest price. The web copy is
  `shared/lib/currencies.ts`; a test compares the two.
- `Event.Currency` is suggested from the seller's country, can change while the event is a draft
  (`PUT /events/{id}/currency`) and is locked by publishing. Tiers follow it; a composite foreign key enforces it.
- Carts and orders hold one currency. Fixed promo codes only apply to their own currency, percentages to every one.
- Fee allowance, fixed fee and starter-plan limits exist per currency (`PlatformFeePolicy`, `modules.ticketing.json`).
- Publishing re-checks every price, and refuses paid tickets when the organizer's own gateway does not take the currency
  (replica `events.payment_connections`).
- Migration `Event_Currency` keeps every row. It was rehearsed twice on a copy of the development database.
- Sample data uses local currencies on a fresh database; an existing one keeps its USD events.

| Threat | Control | Test |
|---|---|---|
| Pay a high price in a weak currency by mixing tickets | Cart, `Order.AddItem` and checkout refuse a second currency | `OrderCurrencyTests` |
| Send another currency or price from a modified client | Tier currency must equal the event's; amounts come from the database | `EventCurrencyTests` |
| Change the currency while the event is being published | Draft-only conditional write plus a concurrency token | `EventCurrencyTests` (race) |
| Change another organization's event | `IEventScoped` with `ManageEvents`; a foreign id answers 404 | `EventCurrencyTests` (isolation) |
| Skip the fee through a currency without a plan | Allowlist only; every currency has a plan, checked at startup | `PlatformFeeOptionsTests` |
| Charge or refund 100 times too much (no-decimal currencies) | Amounts must fit the currency's decimals | `CurrencyMinorUnitsTests`, `PaymentTests` |

Verify: `dotnet test` for Events, Ticketing and Payments, then create a VND event in Studio, buy a ticket and cancel the event.

Open:
- The per-currency fee amounts are proposals and need a business review.
- Prices are not shown in the buyer's own currency yet.

## Done: refunds for every case (2026-12-23)

- Rules and cases: `docs/order-fulfillment-saga.md`, section Refunds. `Common.Domain/Refunds/RefundPolicy.cs` holds the
  five rules. New events start with "automatic until 7 days before"; existing ones got "1 day before".
- Ticketing: `Refunds/` (buyer request, organizer refund, answer, history), `OrderRefunder` works under a lock on the order.
  Payments: `PaymentRefund` with retries, disputes, dashboard refunds and "the seller pays". Attendance: a refunded ticket
  is voided and the door says so; a used ticket is reported back to Ticketing.
- Web: rule selector in the event editor, rule on the event page and in the cart, "Give back tickets" on the order,
  "Refunds to handle" and a refund dialog under Sales in Studio.
- Fixed on the way: Attendance kept only one ticket per event and per attendee (two wrong unique indexes; the migration
  queues the lost messages again); two people changing the same thing at once now get 409 instead of 500; tiers added after publishing
  reach Ticketing; an old Stripe connection learns new currencies on its next sync.
- Migrations `Event_Refund_Policy`, `Order_Refunds`, `Payment_Refunds`, `Ticket_Voiding`: additive apart from the two
  indexes. Rehearsed on a copy of the development database with equal counts and sums.

| Threat | Control | Test |
|---|---|---|
| Refund twice, or more than was paid, by parallel or repeated calls | Row lock on order and payment, one refund id, cap at the rest | `RefundLifecycleTests`, `RefundMoneyTests` |
| Give back another buyer's ticket, or choose the amount | Order and tickets checked against the caller, 404 otherwise; the amount is never taken from the request | `BuyerRefundTests` |
| Use the ticket and take the money | A refund voids the ticket at the door; a used one needs the organizer | `VoidTicketTests`, `BuyerRefundRulesTests` |
| Sell with a generous rule, then tighten it | Published events only accept a more generous rule | `EventRefundPolicyTests` |
| Refund during a bank dispute, so the seller pays twice | Refunds wait while a dispute is open | `RefundLifecycleTests` |
| Forged webhook "refunded" | Signature, then the state is read from the gateway | `RefundLifecycleTests` |
| Staff without finance rights, or another organization, moves money | `ManageFinance` plus a recent second factor; audited; 404 for foreign ids | `OrganizerRefundTests`, `RefundLifecycleTests` |

Verify: `dotnet test` for Ticketing, Payments, Events and Attendance; then buy two tickets, give one back, and refund the
other from Studio.

Open:
- Not tried against real Stripe or PayOS accounts.
- The door learns of new and refunded tickets with a delay of up to about 15 seconds (outbox and inbox intervals).
- The cases under "Not covered" in `docs/order-fulfillment-saga.md`.

## Done: buyer pages in Vietnamese, phone header

- Order, payment, cart, receipt, ticket, transfer, waiting list, profile, "for organizers", sign-in and door pages, plus the
  shared components and network errors, had English text in every language. It now lives in `locales/{en,vi}.ts`.
- `shared/i18n/hardcoded-text.test.ts` fails when text is hardcoded in those files again.
- The signed-in storefront header fits phones from 320 px up.
- "For organizers" links to Studio; it pointed at `/admin`, which no longer exists.
- An order whose tickets were all voided says "No longer valid", not "0 ready to scan".

Verify: `npm test` in `src/Web`; then sign in to the storefront on a phone-sized window and switch to Tiếng Việt.

## Done: Studio and Console in Vietnamese

- Every page of both staff-facing apps reads its text from `locales/{en,vi}.ts`; the hardcoded-text test now covers all
  three apps.
- Country names, months and percentages follow the language chosen in the app, not the browser's.
- The activity log credits Evently staff for Console actions (it said "someone outside your team") and shows an error when
  any of its logs fails to load.
- Evidence links in moderation go through `safe-url`; fee credits accept the step of the account's currency.
- Layout: the Console organizations table no longer hides its actions, "Open your organization" fits 320 px.

Verify: `npm test` in `src/Web`; then open Studio and Console, switch the language and walk through the pages.

Open: legal clauses (seller agreement, publishing policy) and server error messages are English only. The clauses are the
recorded text a seller accepts, so a translation needs its own version and legal review.

## Decision: multi-tenancy
Marketplace with SaaS-style organizer side. **Logical multi-tenancy**: shared DB + shared schema,
`organization_id` on seller data, enforced by one pipeline behavior per module, isolation tests,
later Postgres Row-Level Security as defense-in-depth. No DB/schema/deployment per tenant.

## Next (phase 1 order)
- Phase 2 / to discuss: offline-first signed-QR door scanning, waiting room + realtime stock,
  seat maps, "AI stamp" (meaning to confirm with the user).
