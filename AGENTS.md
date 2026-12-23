# Evently — instructions for AI agents and contributors

Evently is a ticketing marketplace: .NET 11 modular monolith plus two microservices, a YARP gateway, three React apps
(Storefront, Studio, Console), Keycloak for identity. **This repository is public.** Everything below follows from that.

## The one assumption behind every rule

**An attacker has read all of the source, knows every endpoint, flow, table and default, and can run their own copy.**
Security therefore never rests on secrecy: not on hidden URLs, unguessable ids, "nobody will call this", obscure config,
or code that "only our frontend" reaches. A change is acceptable only if it is safe against someone who knows exactly how
it works. When a design needs the attacker not to know something, the design is wrong.

## Hard rules (no exceptions, no "just for now")

1. **Deny by default.** Every endpoint, command and query states who may call it. Authorization is enforced on the server,
   never inferred from the UI. Anything anonymous is listed, justified and abuse-limited.
2. **No usable secret in the repository.** A committed credential may exist only as a development-only constant that
   cannot work outside Development. Production values come from the environment or a secret store.
3. **Fail closed.** Unsafe or missing configuration outside Development stops the process at startup (validators exist for
   this; follow them). Never fall back to a default key, a fake gateway or a permissive setting.
4. **Tenant isolation.** An organization's data is reachable only by its members. A foreign id answers `404`, exactly like a
   missing one. Never trust an organization or user id that came from the client; take the actor from `ICurrentActor`.
5. **Validate everything that crosses a boundary**: every command, every webhook, every outbound URL. Allowlists, not blocklists.
6. **Money and tickets are server truth.** Amounts, prices and stock come from the database, never from the request. A webhook
   is a hint: re-read the state from the provider. Every money-moving step is idempotent.
7. **No new dependency, package source, script download or Docker image without review** (see `.claude/rules/security.md`).
8. **Tests ship with the change.** A bug fix starts with a failing test; a security fix adds a regression test that fails
   without the fix. Nothing is merged with a skipped test, a suppressed analyzer without a reason, or `--no-verify`.
9. **Never weaken a control to get unblocked**: do not disable analyzers, auth, validation, tests, CSP or rate limits.
   Stop and ask the user instead.
10. **Destructive actions need an explicit yes**: dropping data, `reset-dev`, force-push, deleting branches, rewriting
    history, running anything against a non-local environment.

## How to work (always start here)

Run the **`secure-dev-workflow`** skill for any change. It sequences the other skills:

| When | Skill |
|---|---|
| Any change | `secure-dev-workflow` |
| New endpoint, integration, money/identity/data flow | `threat-model` (before coding) |
| Layers, modules, naming, new feature or integration event | `architecture-guard` |
| Writing or reviewing tests | `test-strategy` |
| Anything under `Migrations/` or a schema change | `safe-migrations` |
| Before every commit and every PR | `security-audit` on your own diff |
| Running the stack, browser checks, resets | `local-dev-env` |

Always-on rules live in `.claude/rules/`: `security.md`, `development-process.md`, `ai-agent-accounts.md`, plus path-scoped
`architecture.md`, `database-migrations.md`, `web-frontend.md`.

## Languages

- Everything in the repository is English: code, comments, commits, docs, seed and test data (romanize names).
- The web UI is bilingual (en + vi) through `src/Web/src/shared/i18n/locales/{en,vi}.ts`; Vietnamese lives only there and in
  the Keycloak theme locale. Hardcoded UI text is a bug.
- Talk to the user in Vietnamese.

## Map

- Monolith `src/API/Evently.Api` hosts **Users, Organizations, Events, Attendance**. Microservices: `Evently.Ticketing.Api`
  (**Ticketing**) and `Evently.Payments.Api` (**Payments**, the only holder of gateway credentials). `Evently.Gateway` is the
  only public entry point. `Evently.Console.Api` serves the staff Console from its own realm (`evently-staff`) and is never
  routed through the gateway (`docs/console-isolation.md`). Shared code: `src/Common/*`. Identity and its theme: `infra/keycloak`.
- One Postgres schema per module; modules talk through integration events (outbox/inbox) and, for Ticketing → Payments,
  an authenticated internal API. A module never reads another module's tables.
- Read the current state of the work in `docs/PROGRESS.md` before starting.

## Commands

```powershell
dotnet build Evently.sln                       # warnings are errors (analyzers: SonarAnalyzer, AnalysisMode All)
dotnet test Evently.sln                        # needs Docker (Testcontainers); CI runs it with -m:1
cd src/Web; npm run typecheck; npm test        # web: tsc + vitest;  npm run e2e for Playwright
docker compose up -d --build                   # full local stack (see local-dev-env)
```

## When unsure

Ask the user. A short question is cheaper than an unsafe change that looks finished.
