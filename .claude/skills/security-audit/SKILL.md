---
name: security-audit
description: >
  Security review checklist for an Evently diff, PR or area of code, assuming the source is public. Use before every
  commit and PR on your own changes, and when asked to review or audit code. Covers authorization, tenant isolation,
  input handling, secrets and config, money flows, crypto, abuse limits, frontend, dependencies, CI and migrations, with
  grep patterns and an output format.
---

# Security audit

Audit what changed (`git diff`, or the named area). Report findings with file and line, severity, the attack in one
sentence (who, how, with what knowledge), and a concrete fix. Do not report style issues here (`architecture-guard`).

## 1. Fast scan (run these, then read every hit)

```powershell
git diff --name-only
# Dangerous APIs and bypasses: read each hit in context.
git diff -U0 | Select-String -Pattern "AllowAnonymous|FromSqlRaw|ExecuteSqlRaw|string\.Format|Process\.Start|BinaryFormatter|TypeNameHandling|dangerouslySetInnerHTML|innerHTML|eval\(|new Random\(|Guid\.NewGuid|ServicePointManager|ServerCertificateCustomValidationCallback|UseDeveloperExceptionPage|AllowAnyOrigin|--no-verify|#pragma warning disable|@ts-ignore|: any"
# Possible secrets: print only the line numbers, never the matched text, then inspect those lines of `git diff` yourself.
git diff -U0 | Select-String -Pattern "(secret|password|apikey|api_key|token|private[_ ]?key)\s*[:=]\s*[`"'][^`"']{8,}" | ForEach-Object { $_.LineNumber }
dotnet list package --vulnerable --include-transitive      # when .csproj/package versions changed
cd src/Web; npm audit --omit=dev                           # when package.json/lock changed
```

A match is not automatically a leak (development-only constants and test fakes exist), but every match must be explained.
Never paste a matched secret into chat, commits, PRs or docs.

## 2. Checklist

**Authorization and tenancy**
- [ ] Every new route has an explicit policy; each `AllowAnonymous` is justified and abuse-limited.
- [ ] Org-scoped work implements the `*Scoped` interface with the least capability; foreign ids answer `404`.
- [ ] No identity, organization or role taken from the request as proof; `ICurrentActor` used.
- [ ] Privileged and money actions are audited (denied attempts too); sensitive ones use step-up.
- [ ] Caches, queries and exports are scoped to the organization/user; no cross-tenant joins.

**Input and output**
- [ ] A validator exists with length/range/allowlist rules; no mass assignment.
- [ ] SQL parameterized and schema-qualified; no interpolation into SQL.
- [ ] Outbound URLs are fixed or allowlisted (SSRF); redirects built from config (open redirect).
- [ ] Errors are `ProblemDetails` without internals; logs free of tokens, secrets, card/bank data, OTP, bodies, needless PII.
- [ ] Frontend: no raw HTML sinks; URLs via `safe-url`; colours via validators; i18n used.

**Secrets, config, environments**
- [ ] No secret, key, real data or environment value committed (including tests, docs, seeds, comments).
- [ ] Unsafe or missing config fails closed at startup outside Development; no `?? "default-secret"`.
- [ ] Dev-only code is unreachable outside Development (environment **and** opt-in flag) and a test says so.
- [ ] No new default credential that works outside local development.

**Money, tickets, concurrency**
- [ ] Amounts, prices, stock come from the database; provider state is re-read, webhooks are verified, scoped, idempotent.
- [ ] Refunds, transfers, promo use, stock changes are safe under concurrency (locks/unique index) and tested.
- [ ] Tickets/promo codes/QR payloads are unguessable, owner-bound, single-use, not enumerable.

**Crypto**
- [ ] No custom crypto; AES-GCM with associated data; `RandomNumberGenerator`; `FixedTimeEquals` for secrets/signatures.

**Abuse resistance**
- [ ] New anonymous/expensive paths have `.RequireRateLimiting(...)` (sensitive/checkout/webhook/export), size caps and pagination caps, and a test; client addresses are never read from raw forwarded headers.
- [ ] Money, access and moderation actions use `StepUpPolicies.RecentSensitiveAction`; new response headers or external origins keep the CSP strict.

**Supply chain and CI**
- [ ] New packages/images/Actions reviewed (maintainer, age, license, scripts), pinned, lockfile updated, justified.
- [ ] Workflows keep minimal `permissions`; no secret echoed; no unreviewed third-party action on a trusted branch.

**Data and migrations**
- [ ] Migration preserves data, was dumped and tried on a copy with data (`safe-migrations`); constraints enforced in the DB.

**Process**
- [ ] Tests cover the negative and abuse cases; no skipped/deleted tests; no suppression without a reason.

## 3. Severity

| Level | Meaning | Examples |
|---|---|---|
| **Critical** | Remote exploit of data, money or accounts with only public knowledge | Missing auth, IDOR across tenants, forgeable webhook, default key valid in prod |
| **High** | Exploit needs a precondition (account, timing) | Race on refunds/stock, SSRF, privilege escalation, secret in logs |
| **Medium** | Weakens defence in depth or leaks limited data | Missing rate limit, verbose errors, weak validation |
| **Low** | Hardening | Header, logging, naming of a security control |

## 4. Output

```
## Security audit — <scope>
Critical (n) / High (n) / Medium (n) / Low (n)
1. [Severity] path:line — attack in one sentence → fix
Verified: <what was run and its result>     Not verified: <what was not>
```

Offer to fix Critical and High immediately, each with a regression test. Never mark a change safe because the scan found
nothing; say what was and was not examined.
