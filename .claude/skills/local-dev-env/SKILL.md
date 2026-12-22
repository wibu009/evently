---
name: local-dev-env
description: >
  How to run, inspect, verify and (carefully) reset the Evently local stack, and how an AI agent signs in to Studio and
  Console with the dedicated AI agent accounts (password plus a computed TOTP) without touching the human developer's
  accounts. Use for browser checks, end-to-end verification, debugging the running stack, or when accounts or data look wrong.
---

# Local dev environment

Local only. Nothing here applies to a shared, demo, staging or production environment. Read `.claude/rules/ai-agent-accounts.md`.

## Run

```powershell
docker compose up -d --build            # full stack: APIs, gateway, three web apps, Keycloak, Postgres, Mongo, Redis, RabbitMQ, Mailpit, Seq, Jaeger
docker compose up -d --build <service>   # rebuild one service (evently.api, evently.ticketing.api, evently.payments.api, evently.console.api, evently.web, evently.studio, evently.console)
docker compose ps; docker logs <container> --since 5m
dotnet run --project src/Aspire/Evently.AppHost      # or F5 on the AppHost in an IDE (Aspire dashboard)
```

| What | URL |
|---|---|
| Storefront / Studio / Console (compose) | `http://localhost:3000` / `:3001` / `:3002` (Vite dev: `:5173` / `:5174` / `:5175`) |
| Evently API / Ticketing / Payments / Gateway | `:5000` / `:5004` / `:5006` / `:5002` |
| Console API (staff only, not behind the gateway) | `:5008` |
| Keycloak (admin `admin`/`admin`, local only) | `http://localhost:18080` |
| Mailpit (`evently.mailpit`) / Seq / Jaeger / RabbitMQ | `:8025` / `:8082` / `:16686` / `:15672` |

Before verifying, make sure the stack runs **your** code: images are only rebuilt by `--build`. If behavior looks stale, or
the schema does not match the code (missing schemas, migration errors in the host logs), rebuild; do not debug old images.
Seeding takes a few minutes on a fresh database (`docker logs evently.api` ends with `Seeded the design showcase`).

## Reset (destructive: ask first)

`scripts/reset-dev.ps1` / `.sh` removes `.containers` (databases, queue, **Keycloak data including the developer's OTP
enrollment**). Do not run it, and do not drop databases or volumes, without the user's yes. Before any destructive step
take a `pg_dump` (see `safe-migrations`). Prefer recreating only what is broken (for example the Postgres database) and tell
the user what was lost. Keycloak users already exist in Keycloak when Postgres is recreated; the app re-imports them
within about 20 seconds (`KeycloakUserSyncService`).

## Sign in as an AI agent

Accounts: `ai.organizer@evently.local` for Studio/Storefront (organization **AI Sandbox**), `ai.admin@evently.local` for
Console. Password is `DemoPassword` and the TOTP secret is `AiOtpSecret`, both in
`src/API/Evently.Api/Seeding/DemoCredentials.cs`. They exist only when `SampleData:AiAgentAccounts=true` (set by the local
run profiles). If they are missing, say so; do not use the human accounts.

1. Open the app (for example `http://localhost:3001/`); it redirects to Keycloak.
2. Fill `#username` and `#password` and submit (the browser pane's JavaScript tool is enough).
3. The next page asks for `input[name="otp"]`. Compute the code **right before** submitting (RFC 6238: SHA-1, 6 digits, 30 s;
   the HMAC key is the UTF-8 bytes of the `AiOtpSecret` text; avoid the last 3 seconds of a window). Do this in a throwaway
   script outside the repository, reading the constant from the seeder source; do not print the secret or commit the script.
   With a Unix-like shell and `oathtool`: `oathtool --totp --base32 "$(printf '%s' "$SECRET" | base32)"`.
4. Studio asks for the second factor on every sign-in, Console only accepts staff. A browser session that is signed in as one
   account must be signed out first (`http://localhost:18080/realms/evently/protocol/openid-connect/logout`, confirm) before
   using the other; Keycloak keeps one SSO session per browser and realm. Console sign-ins live in the staff realm:
   `http://localhost:18080/realms/evently-staff/protocol/openid-connect/logout`.
5. When finished, sign out and remove what you created in AI Sandbox.

## Browser verification checklist

Check light and dark themes, both languages (language switcher; Vietnamese text must not overflow), narrow and wide
viewports, loading/empty/error states, keyboard use, and one negative case (an action the account must not perform). Read
page text/accessibility tree rather than relying on screenshots alone. Reset any viewport emulation when done.

## Do not

- Use `organizer@`, `admin@`, `member@`, `promoter@` or any account the developer created, or their authenticator.
- Enable the AI accounts, demo accounts or `SampleData` on a shared or internet-reachable host.
- Point these credentials, or this stack's tokens, at anything that is not `localhost`.
- Commit local data, `.containers`, dumps, `.claude/settings.local.json`, or screenshots that show codes.
