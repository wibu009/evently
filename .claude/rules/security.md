# Security rules (always on)

The source is public: assume the attacker knows every flow (see `.claude/CLAUDE.md`). These rules are requirements, not
advice. If a change cannot meet one, stop and ask the user; do not work around it.

## Secrets and configuration

- No real secret in git, in tests, in docs, in logs, in chat output, in issue/PR text. Development-only constants (the demo
  password, the AI agent OTP secret, the `evently-internal-dev-key`) are allowed only because they are unusable outside
  Development; never add another one that would work elsewhere.
- Secrets come from environment variables or a secret store. Typed options classes validate them at startup
  (`IValidateOptions<T>` + `ValidateOnStart`) and **fail closed** outside Development: missing, default, test-mode,
  too short, or the built-in development value are all refused. Copy the pattern of `PaymentsOptionsValidator`.
- Never fall back to a default in code (`config["X"] ?? "dev-key"` is a vulnerability). Missing means locked, not open.
- Development-only code (fake gateway, seeders, simulators, dev keys, demo accounts) must be unreachable outside
  Development: guard it by environment **and** an explicit opt-in setting, and cover the guard with a test.
- A secret that was ever exposed is burned: rotate it, do not just delete the line.
- `.env`, `*.local.json` and similar stay git-ignored; `.env.example` holds names only.

## Authentication and authorization

- Every endpoint calls `.RequireAuthorization(...)` with an explicit policy: `AppPolicies.Customer`, `Organizer`
  (Studio, step-up LoA 2) or `PlatformAdmin` (Console, Evently staff only), or a named permission. `AllowAnonymous` needs a
  written reason in the endpoint and a place in the threat model; anonymous endpoints also need abuse limits.
- Organization-scoped work implements `IOrganizationScoped` (or `IEventScoped`, `ITicketTypeScoped`, `IPaymentScoped`,
  `IPromoCodeScoped`) with the minimum `RequiredCapability`. The pipeline behavior checks membership; do not re-implement it
  per handler, and never skip it for "internal" callers.
- A request about something the caller may not see returns `404`, identical to a missing one. No `403` that confirms existence.
- Identity comes from the token (`ICurrentActor`). Never accept `userId`, `organizationId` or `role` from a body/query as proof.
- Sensitive actions (payout and payment-connection changes, refunds, role changes, destructive admin actions) use
  `StepUpPolicies.RecentSensitiveAction` (second factor **and** a sign-in within 15 minutes, RFC 9470 `max_age`) and are
  written to the audit log, denied attempts included. A missing or malformed `auth_time` fails closed.
- Service-to-service calls authenticate with a strong shared secret compared in constant time
  (`CryptographicOperations.FixedTimeEquals`); the internal API is never routed through the gateway.

## Input and output

- Every command has a FluentValidation validator with length caps, ranges and allowlists. Reject, do not "fix up", input.
- SQL: EF LINQ or Dapper with parameters only. No string-built SQL, no `FromSqlRaw` with interpolation; raw SQL is
  schema-qualified.
- Outbound HTTP goes only to fixed hosts or an explicit allowlist (SSRF). User-supplied URLs are parsed, scheme-checked
  (`https`), host-checked and never fetched server-side without that.
- Redirect and return URLs are built from configuration, never from request values (open redirect).
- Every HTTP response carries the security headers (`UseApiSecurityHeaders`, nginx for the web apps). The web CSP has no
  inline script and no `unsafe-eval`; a new external origin is added to the CSP deliberately, not by loosening it.
- Returned errors are `ProblemDetails` without stack traces, SQL, internal ids or provider messages. Logs never contain
  tokens, passwords, card or bank data, OTP, full request bodies or unnecessary personal data.
- Do not bind request models onto entities (mass assignment). Map explicit fields.
- Free text shown to others is escaped by the framework. Never `dangerouslySetInnerHTML`, `innerHTML`, `eval`, or
  user-controlled CSS/URLs without the existing validators (`safe-url`, hex-colour validation).

## Cryptography and tokens

- No home-made crypto. Use AES-GCM with associated data (the credential vault is the model), `RandomNumberGenerator` for
  anything secret, constant-time comparison for secrets and signatures.
- Ids (`Guid.CreateVersion7()`) are identifiers, not secrets. Access never depends on an id being hard to guess.
- Tokens: short-lived, audience and authorized-party validated, stored by `oidc-client-ts` in `sessionStorage` only.
  Nothing secret in `VITE_*` variables or in the bundle.
- Webhooks: verify the signature with a tolerance window, scope to the connection, treat the body as a hint and re-read
  the state from the provider, and make processing idempotent.

## Abuse resistance

- Anything anonymous or expensive (sign-up, search, promo-code attempts, ticket lookups, report forms, exports) needs
  rate limiting, size caps and pagination limits. The shared limiter lives in `src/Common/Evently.Common.Security` (every
  host calls `AddAbuseProtection`; clients are limited before authentication and users after it). An endpoint that sends
  email, starts a checkout, moves money, takes a webhook or exports data adds
  `.RequireRateLimiting(RateLimitPolicies.Sensitive|Checkout|Webhook|Export)`; a new anonymous endpoint also gets a test
  for the limit and is listed in the threat model. Never read `X-Forwarded-For` yourself: the client address comes from
  `ClientKey` behind the trusted-proxy settings. Volumetric DDoS is a CDN/WAF job; do not claim the app limits cover it.
- Pagination has a hard cap, bodies a size cap (Kestrel limits come from `AbuseProtection:Limits`), and long work a timeout.
- Races are attacks: stock, promo-code use, refunds and transfers must be safe under concurrency (row locks, unique indexes,
  idempotency keys) and have a test.
- Promo codes, tickets and QR payloads must not be enumerable or replayable: unguessable, bound to the owner, single use.

## Supply chain

- New NuGet/npm package: check maintainers, age, download count, license, transitive size and install scripts; prefer
  what the framework already offers; pin exact versions; commit lockfiles; justify it in the PR.
- Never pipe a download into a shell, never run a script from an unreviewed source, never add a package source.
- Docker base images use pinned tags; do not add `latest`. Scans to run before a PR: `dotnet list package --vulnerable
  --include-transitive`, `npm audit --omit=dev` in `src/Web`.
- GitHub Actions use pinned major versions or SHAs and the minimum `permissions`; no secrets in workflow logs.

## Never

- Disable or loosen an analyzer, validator, auth policy, CSP, CORS rule or test to make something pass.
- Use real credentials, real personal data or production endpoints in development or tests.
- Commit files such as `.claude/settings.local.json`, dumps of a database, `.env`, keys, certificates.
- Add telemetry, third-party scripts or external calls that send user data anywhere without the user's explicit yes.
