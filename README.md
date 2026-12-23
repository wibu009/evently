# Evently

Evently is a ticketing marketplace. Organizers build event pages and sell tickets, fans buy and transfer them, and Evently
staff moderate the platform. It is a .NET 11 modular monolith with separate services for ticketing, payments and the staff
Console, a YARP gateway, three React apps and Keycloak for identity.

**This repository is public**, so security never depends on hiding how something works. See
[Security](#security) and [`.claude/rules/security.md`](.claude/rules/security.md).

## Contents

- [Quick start](#quick-start)
- [What it does](#what-it-does)
- [Architecture](#architecture)
- [Local development](#local-development)
- [Identity and sign-in](#identity-and-sign-in)
- [Payments](#payments)
- [Security](#security)
- [Deployment checklist](#deployment-checklist)
- [Testing and CI](#testing-and-ci)
- [Contributing](#contributing)
- [Troubleshooting](#troubleshooting)

## Quick start

Only Docker is needed:

```bash
docker compose up -d --build
```

The first start takes a few minutes: it builds the images, imports the Keycloak realms, applies the migrations and seeds
sample data. Then open:

| App | URL | For |
|---|---|---|
| Storefront | <http://localhost:3000> | Fans: browse, buy, transfer tickets |
| Studio | <http://localhost:3001> | Organizers: events, sales, team, payouts |
| Console | <http://localhost:3002> | Evently staff |
| Mailpit | <http://localhost:8025> | Every email the system sends locally |

The [demo accounts](#sample-data-and-demo-accounts) are listed below. To code and debug, use
[.NET Aspire](#run-with-net-aspire) instead.

## What it does

**Fans (Storefront)**

- Browse and search events without an account; guided checkout with a time-limited reservation (15 minutes by default).
- Promo codes, waiting list for sold-out tickets, and refunds: buyers give single tickets back under the rule the organizer chose.
- Ticket transfer in two steps: the new owner has to accept. The QR code appears 24 hours before the show.
- "Lock my account" ends every session and sends a link for a new password.

**Organizers (Studio)**

- Several organizations per account, team roles and invitations, an activity log.
- Event and organization pages with many layouts, typefaces, textures and content sections; quick setups by type of event.
- Free and paid ticket tiers, order limits, promo codes, QR check-in at the door (camera or typed code).
- Own payment gateway (Stripe Connect or PayOS), sales and fee ledger, receipts, statements and CSV exports.
- Sales limits that grow with the organization (Starter, Established, Verified).

**Evently staff (Console)**

- Verification, suspension, content moderation, takedown with refunds, platform revenue and fee accounts.
- Personal data is masked; reveals and exports are limited, approved and logged.

### Event pages: setups and sections

Studio offers two speeds. **Quick setup**: pick the type of event (concert, festival, conference, workshop, sports,
charity...) and the page gets a matching look and the right sections; what is already written stays. **Page sections**: add,
hide, drag and style sections (line-up, schedule, people, partners, questions, entry rules, highlights, numbers, quotes,
text, countdown), each in several arrangements and backgrounds, with pasted lists and suggested texts. Sections are stored
per event (`PUT /events/{id}/content-blocks`), validated and screened on the server; empty or hidden ones never reach visitors.

## Architecture

| Host | Port | Contains |
|---|---|---|
| `Evently.Gateway` | 5002 | YARP reverse proxy, the only public entry point |
| `Evently.Api` | 5000 | Modular monolith: **Users**, **Organizations**, **Events**, **Attendance** |
| `Evently.Ticketing.Api` | 5004 | **Ticketing**: carts, stock, orders, tickets, promo codes, revenue |
| `Evently.Payments.Api` | 5006 | **Payments**: gateways, credential vault, refunds, webhooks; the only holder of gateway credentials |
| `Evently.Console.Api` | 5008 | Staff routes only, own realm, never behind the gateway |

- **Modules** have five projects each (`Domain`, `Application`, `Infrastructure`, `Presentation`, `IntegrationEvents`), their
  own Postgres schema and their own `DbContext`. A module never reads another module's tables; architecture tests enforce it.
- **Communication** is by integration events over RabbitMQ with an outbox and an idempotent inbox. Modules keep local copies
  of what they need. Ticketing calls Payments through an authenticated internal API.
- **Domain-driven design and CQRS**: commands go through aggregates and EF Core, queries use Dapper.
- **Sagas** (MassTransit): order fulfillment (payment, tickets, expiry, refund) and event cancellation. See
  [`docs/order-fulfillment-saga.md`](docs/order-fulfillment-saga.md).

### Technologies

| Area | Used |
|---|---|
| Backend | ASP.NET Core 11, EF Core, Dapper, MediatR, FluentValidation, MassTransit, Quartz.NET, YARP |
| Data | PostgreSQL 17, MongoDB 8 (read models), Redis (cache and carts), RabbitMQ 4 |
| Identity | Keycloak 26.4, Keycloakify login theme |
| Web | React 19, TypeScript, Vite, Tailwind CSS 4, TanStack Query; English and Vietnamese |
| Payments | Stripe (including Connect), PayOS, a fake gateway for development |
| Observability | OpenTelemetry, Serilog, Seq, Jaeger or the Aspire dashboard |
| Orchestration | Docker Compose, .NET Aspire 17 |

### Repository layout

```
src/API        hosts (monolith, Ticketing, Payments, Console, gateway)
src/Modules    one folder per module
src/Common     shared building blocks, including rate limits and security headers
src/Web        the three React apps (src/apps/storefront, studio, console)
src/Aspire     AppHost and service defaults
infra/keycloak realms, login theme, extension and the scripts that generate them
docs           design notes and current progress
test           unit, integration, architecture and end-to-end tests
```

## Local development

### Run with .NET Aspire

Best for coding and debugging. Needs [Docker](https://www.docker.com/products/docker-desktop/), the
[.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) and [Node.js 26](https://nodejs.org/) (only for the web apps;
set `EVENTLY_SKIP_WEB=true` to leave them out).

`Evently.AppHost` starts the infrastructure and all APIs, installs the web packages when they are missing and starts the web
apps with hot reload (Storefront `:5173`, Studio `:5174`, Console `:5175`).

- **Visual Studio**: open `Evently.sln` and press **F5**.
- **JetBrains Rider**: pick **Evently (Aspire Full Stack)** or **Evently (Aspire Backend Only)**.
- **VS Code and similar**: press **F5** and pick **Evently (Aspire Full Stack)**.
- **Command line**:

```bash
dotnet run --project src/Aspire/Evently.AppHost
```

### Run with Docker Compose

```bash
docker compose up -d --build                 # everything
docker compose up -d --build evently.web     # rebuild one service after a change
docker compose logs -f evently.api
```

Images are rebuilt only with `--build`. Do not run Compose and Aspire at the same time: they share ports such as
`18080` (Keycloak) and `8025` (Mailpit).

### Services and ports

| Service | URL | Note |
|---|---|---|
| Storefront / Studio / Console | `:3000` / `:3001` / `:3002` (Compose), `:5173` / `:5174` / `:5175` (Aspire) | |
| Gateway | <http://localhost:5002> | |
| Evently API | <http://localhost:5000/scalar> | API reference |
| Ticketing API | <http://localhost:5004/scalar> | API reference |
| Payments API | <http://localhost:5006/scalar> | API reference |
| Console API | <http://localhost:5008/scalar> | API reference, staff only |
| Keycloak | <http://localhost:18080> | `admin` / `admin`, development only |
| Mailpit | <http://localhost:8025> | Local inbox |
| RabbitMQ | <http://localhost:15672> (Compose) | `guest` / `guest`, development only |
| Seq | <http://localhost:8082> (Compose) | Logs |
| Jaeger | <http://localhost:16686> (Compose) | Traces |
| Aspire dashboard | <http://localhost:15187> (Aspire) | Logs, traces, metrics |

The API references exist in Development only.

### Sample data and demo accounts

In development, the API seeds a rich sample data set on startup (configurable via `SampleData:Enabled`):
a base catalog with orders and fans, a design showcase (12 more organizations with 36 events, each page with its own look,
see `SampleShowcase.cs`; also added to a database that already has data), and demo accounts (registered in Keycloak), among
them:

| Account | Email | Password |
|---------|-------|----------|
| Demo admin* | `admin@evently.local` | `Evently123!` |
| Demo member | `member@evently.local` | `Evently123!` |

\* Evently staff: lives in the realm `evently-staff` and signs in to the Console only, where it enrolls its own
authenticator at the first sign-in. The member account keeps the default `Member` role. Roles are managed in Keycloak (the Users
module syncs Keycloak-created users into its own store). The credentials are public, so the staff account is created
**only** when `SampleData:StaffAccounts=true` (the local run profiles set it; compose reads `DEMO_STAFF_ACCOUNT`, default
`true`). A demo or any shared host leaves it off (the default) and creates staff accounts through Keycloak itself.

#### AI agent accounts

These accounts are **dedicated to any AI agent used for local development** (Claude, Antigravity, Copilot, Codex or any
other): agents sign in with them and never with the developer's own accounts or authenticator. Studio and Console always ask
for a second factor, so the accounts are enrolled with a fixed authenticator secret.

| Account | Email | Password | Use |
|---------|-------|----------|-----|
| AI organizer | `ai.organizer@evently.local` | `Evently123!` | Studio and Storefront; owns the empty **AI Sandbox** organization (seller of record ready) |
| AI administrator | `ai.admin@evently.local` | `Evently123!` | Console only (realm `evently-staff`) |

The one-time code is a standard TOTP (SHA-1, 6 digits, 30 s). The secret is the `AiOtpSecret` constant in
`src/API/Evently.Api/Seeding/DemoCredentials.cs`; Keycloak takes the HMAC key from the UTF-8 bytes of that text. The
credentials are public (they are in the repository), so the accounts are created **only** when
`SampleData:AiAgentAccounts=true`, which only the local run profiles set (docker-compose, Aspire, launch settings; compose
reads `AI_AGENT_ACCOUNTS`, default `true`). A demo, staging or any shared host must leave it off (the default) and must not
run in Development mode.

### Reset the local state

**This deletes all local data**: databases, queues and Keycloak, including the authenticators you enrolled.

```powershell
./scripts/reset-dev.ps1        # Compose data and the Keycloak volume
./scripts/reset-dev.ps1 -All   # also every Aspire data volume
```

```bash
./scripts/reset-dev.sh         # --all for the Aspire volumes
```

## Identity and sign-in

Keycloak owns every password, code and passkey. The apps never show a password field; they use Authorization Code with PKCE
(`oidc-client-ts`), keep tokens in `sessionStorage` and rotate refresh tokens.

| Realm | Accounts | Apps |
|---|---|---|
| `evently` | Fans and organizers | Storefront (password; second factor when needed), Studio (always a second factor) |
| `evently-staff` | Evently staff, created by an operator | Console (always a second factor, short sessions) |

- An account of one realm means nothing in the other.
- **Step-up**: transfers, refunds, price changes, payment connections and similar actions ask for the second factor again, or
  for a recent sign-in. The API answers `401` with `insufficient_user_authentication` and the app sends the person to
  Keycloak and back.
- **Account protection**: a password alone cannot add an authenticator, a mailbox alone cannot replace one, and changes are
  announced by email. An account with an authenticator also gives its code to reset a forgotten password. Somebody who lost the device
  needs staff to remove it in Keycloak.
- Password policy: 10 characters with upper case, lower case and a digit. Repeated failures lock the account temporarily.

### Realm configuration

Both realms are generated by [`infra/keycloak/scripts/configure_apps.py`](infra/keycloak/scripts/configure_apps.py) into
[`infra/keycloak/realm`](infra/keycloak/realm). Change the script, not only the JSON.

**Keycloak imports a realm only when it does not exist yet.** To pick up a change, either apply it in the admin console or
delete the Keycloak data (`./.containers/identity` for Compose, the volume `evently-keycloak-data` for Aspire).

### Building the login theme

The theme is a standalone Vite project in `infra/keycloak/theme` (React + Tailwind +
[Keycloakify](https://github.com/keycloakify/keycloakify) v11), so the storefront build is
untouched. It covers every default login page (sign-in, registration, forgot password,
OTP enrollment/entry, WebAuthn register/authenticate/passkeys, required actions,
verify-email, update-password…).

```bash
cd infra/keycloak/theme
npm ci
npm run build-keycloak-theme   # vite bundle + keycloakify → dist_keycloak/*.jar
```

`build-keycloak-theme` uses Apache Maven when it is installed; on Windows machines without a
Java toolchain a shim (`tools/maven-shim/`) packages the identical JAR (the
generated POM has no dependencies for this theme configuration).

The built JAR is committed at `infra/keycloak/providers/evently-keycloak-theme.jar` and
bind-mounted to `/opt/keycloak/providers/` by both runmodes; the realm sets
`loginTheme: "evently"`. Rebuild and re-copy the jar into `infra/keycloak/providers/` after
theme changes, then restart the stack (providers load at boot).

`infra/keycloak/providers/evently-keycloak-extension.jar` (second-factor enrollment rules and account alert emails) is built
from [`infra/keycloak/extension`](infra/keycloak/extension) with `python infra/keycloak/scripts/build_extension.py` and is
mounted the same way.

## Payments

- **Development** uses a fake gateway with Approve and Decline buttons. No keys are needed. It is refused outside Development.
- **Stripe test mode**: copy `.env.example` to `.env`, set `PAYMENTS_PROVIDER=Stripe` and the test keys, then restart. Live
  keys are refused in Development. To receive webhooks locally, run `docker compose --profile stripe up -d`. With Aspire, use
  the `dotnet user-secrets` commands in `src/Aspire/Evently.AppHost/Program.cs`.
- **Organizer gateways**: Stripe through Connect (only the account id is stored) or PayOS (credentials encrypted with
  AES-GCM). A gateway with another merchant account starts after 24 hours, and any owner can stop it before.
- **Currencies**: an event sells in one of 20 currencies (`Currencies.cs`). It is suggested from the seller's country and
  fixed when the event is published. Buyers pay exactly that amount; Evently never converts. A cart and an order hold one
  currency.
- **Selling without a matching gateway**: an organizer whose own gateway does not take the event's currency cannot publish
  paid tickets. Set `Events:Payments:RequireOrganizerConnection` to `true` to also refuse organizers without a gateway.
- **Platform fee** (`Ticketing:PlatformFees`): 2 % plus a fixed amount per paid ticket, at most 5 %, after a free yearly
  allowance. The allowance and the fixed amount are set per currency (10,000 and 0.25 in USD) under
  `Ticketing:PlatformFees:Currencies:{CODE}`. The older top-level amounts stop the service at startup.
- **Refunds**: the organizer picks a rule per event (none, on request, or automatic until 30, 7 or 1 day before the start).
  Buyers see it before they pay. A canceled event is always refunded in full; a moved one opens a refund window. When a
  gateway cannot send money back (PayOS), the organizer pays the buyer and confirms it in Studio. Details:
  [`docs/order-fulfillment-saga.md`](docs/order-fulfillment-saga.md#refunds).
- **Stripe webhooks** must deliver `payment_intent.succeeded`, `payment_intent.payment_failed`, `payment_intent.canceled`,
  `charge.refunded`, `refund.created`, `refund.updated`, `refund.failed` and `charge.dispute.created|updated|closed`. A
  restricted key also needs permission to read disputes.
- Amounts and stock always come from the database. Webhooks are verified, and the state is read again from the provider.

## Security

### Abuse protection and security headers

The source is public, so every limit below is meant to hold against someone who knows exactly how it works.

- **Rate limiting and load shedding** (`src/Common/Evently.Common.Security`, bound from `AbuseProtection`): a per-client
  limit before authentication (an IPv6 /64 counts as one client), a per-user limit after it, stricter named policies on
  sign-up, abuse reports, invitations, payment connections and refunds (`sensitive`), carts and orders (`checkout`),
  provider webhooks (`webhook`) and CSV exports (`export`), a cap on requests in flight per client, a global cap that
  sheds load with `503` instead of falling over, and escalating temporary blocks for clients that keep hitting limits
  (bounded memory, so rotating addresses cannot exhaust it). Refusals are `429`/`503` ProblemDetails with `Retry-After`.
  New endpoints that send email, start a checkout or export data must call `.RequireRateLimiting(RateLimitPolicies.X)`.
- **Slow and oversized requests**: Kestrel header/body timeouts, minimum data rate (slowloris), size and connection caps,
  and request timeouts. The static web containers add nginx `limit_req`/`limit_conn` and short timeouts.
- **Client address**: forwarded headers are trusted only from the proxies you list. Outside Development a host that sits
  behind the gateway or a load balancer **fails to start** unless `ForwardedHeaders:KnownProxies` or `KnownNetworks`
  lists them (otherwise every user would share the proxy's address, or a client could pick its own). The gateway runs with
  `AbuseProtection:Role=Edge`; give each of its routes `RateLimiterPolicy` (see the Development routes) so the named limits
  apply at the edge too.
- **What this does not do**: volumetric (network-layer) DDoS has to be absorbed before it reaches the application. Put the
  public gateway and the web apps behind a CDN/WAF or a provider with DDoS mitigation (and let it set the real client
  address through the trusted proxy settings). The application limits keep a small origin usable and stop cheap
  application-layer floods; they do not replace that.
- **Security headers**: the JSON APIs and the gateway send `nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`, a
  restrictive `Content-Security-Policy` (outside Development, where the API reference UI needs scripts), HSTS over HTTPS and
  `Cache-Control: no-store` for authenticated responses. The web containers send a CSP without inline scripts
  (`script-src 'self' https://js.stripe.com`; the theme bootstrap is the static `theme-init.js`) whose `connect-src` is
  generated from the same origins the app was built to call (`src/Web/Dockerfile`, `src/Web/nginx`). A new external
  origin (an iframe, an image host, an API) must be added to that policy on purpose.
- **Recent sign-in for money and access changes**: payment connections, refunds, seller details, member roles and the
  Console moderation and fee actions require the second factor **and** a sign-in within the last 15 minutes
  (`StepUpPolicies.RecentSensitiveAction`, RFC 9470 `max_age` on the `auth_time` claim). Otherwise the API answers `401`
  with `insufficient_user_authentication`, and the apps send the person back through Keycloak.
- **CI** (`.github/workflows`): build and tests, CodeQL, dependency review, gitleaks (`.gitleaks.toml`) and Dependabot,
  with least-privilege permissions and pinned actions.

### Console isolation

The Console is a separate product surface: its own Keycloak realm (`evently-staff`), its own API host
(`Evently.Console.Api`, port 5008, never behind the public gateway) and its own token audience. The marketplace hosts do not
map a single `console/*` route. The Console host assumes a staff account can be stolen: personal data is masked by default,
seeing or exporting it needs a recent second factor, a written reason and quota, an export also needs a second member of
staff, every access is written to an append-only log, and an account can be locked with immediate effect. Outside
Development the host refuses to start without a network allowlist, https, an alert mailbox and SMTP.
Details, limits and operation: [`docs/console-isolation.md`](docs/console-isolation.md).

## Deployment checklist

The local stack is for development only. Outside Development the hosts refuse to start with missing or unsafe values, but
check these yourself:

- `ASPNETCORE_ENVIRONMENT` is not `Development`; `SampleData:*` stays off.
- HTTPS everywhere, `Authentication:RequireHttpsMetadata=true`, real issuers and audiences.
- Keycloak runs in production mode with its own database and admin credentials. `KC_HOSTNAME` is its public address:
  otherwise links in emails can carry an internal host name. Mount both jars from `infra/keycloak/providers`.
- Secrets come from the environment or a secret store, for example `Users__KeyCloak__ConfidentialClientSecret`,
  `Payments__InternalApiKey` (the same value as `Ticketing__PaymentsService__InternalApiKey`),
  `Payments__Vault__MasterKeyBase64` and `Payments__Stripe__*`.
- Mail leaves over TLS: every host with `Email__Smtp__Host` also needs `Email__Smtp__EnableSsl=true`, or it does not start.
- Before you deploy a version that changes the refund messages, let the outbox tables run empty: stop new orders, wait, then
  update Ticketing and Payments together.
- `Cors:AllowedOrigins` lists only your own web addresses.
- `ForwardedHeaders:KnownProxies` or `KnownNetworks` lists your proxies.
- The gateway routes are in `appsettings.Development.json` only. Provide `ReverseProxy` routes for your environment, never for
  `internal/*` or `console/*`, and keep specific routes ahead of the catch-all.
- The Console has a network allowlist (`Console:AllowedNetworks`), an alert mailbox and SMTP. Plan two staff accounts:
  exports need a second person.
- Migrations run at startup in Development only. For a release, back up the database first and apply them yourself
  (`dotnet ef`, one `DbContext` per module; see `.claude/skills/safe-migrations`).

## Testing and CI

```bash
dotnet build Evently.sln        # warnings are errors
dotnet test Evently.sln -m:1    # needs Docker (Testcontainers)

cd src/Web
npm ci
npm run typecheck
npm test                        # unit tests
npm run e2e                     # Playwright, needs the running stack
```

`-m:1` runs one test project at a time. Without it, a small machine starts too many containers at once.

GitHub Actions run the build and all tests, dependency audits, dependency review, CodeQL and a secret scan on pull requests
into `main`.

## Contributing

- Work on `develop` or a short branch from it and open a pull request into `main`. CI has to be green.
- Read [`docs/PROGRESS.md`](docs/PROGRESS.md) for the current state and [`AGENTS.md`](AGENTS.md) or
  [`.claude/CLAUDE.md`](.claude/CLAUDE.md) for the rules. They apply to people and AI agents alike.
- Code, comments and docs are in English. Text in the web apps goes into both `en.ts` and `vi.ts`.
- Never commit a secret. A fix comes with a test that fails without it.

## Troubleshooting

- **A service keeps restarting**: read its log with `docker compose logs -f <service>`. It is often waiting for Postgres,
  RabbitMQ or Keycloak. The APIs answer on `/health` and `/alive`.
- **A change does not show up**: rebuild the image with `docker compose up -d --build <service>`.
- **A realm change does not show up**: see [Realm configuration](#realm-configuration).
- **No email arrives**: look in Mailpit; local mail never leaves your machine.
- **A port is in use**: stop the other stack (Compose or Aspire).

## License

MIT, see [LICENSE](LICENSE).
