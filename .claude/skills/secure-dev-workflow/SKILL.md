---
name: secure-dev-workflow
description: >
  Mandatory workflow for ANY change to the Evently repository (feature, fix, refactor, config, migration, UI, CI).
  Sequences understanding, threat modeling, design, tests, implementation, quality gates, security self-review, docs and
  commit/PR, and states what must be reported. Use at the start of every task and again before declaring it done.
  The repository is public: every change must stay safe against an attacker who knows the whole codebase.
---

# Secure development workflow

Follow the steps in order. Do not skip a step because the change "is small"; small changes are where holes get in.
Rules referenced here: `.claude/CLAUDE.md`, `.claude/rules/security.md`, `.claude/rules/development-process.md`.

## 0. Classify the change

Pick every row that applies; each adds required steps.

| The change touches | Required extras |
|---|---|
| A new or changed endpoint, command, webhook, internal API | `threat-model` before code; negative tests; `security-audit` |
| Identity, roles, step-up, tokens, Keycloak realm/theme | `threat-model`; human review flag; no weakening of flows |
| Money, payments, refunds, fees, payouts, credentials | `threat-model`; idempotency + concurrency tests; human review flag |
| Personal data, files, URLs, emails, exports | `threat-model` (privacy, SSRF, injection); log review |
| A database schema or migration | `safe-migrations` (dump, data-preserving, tested on a copy) |
| A new dependency, Docker image, Action, script | supply-chain review in `security.md`; justify in the PR |
| UI | i18n en+vi, dark+light, browser check via `local-dev-env` |
| Configuration or a secret | fail-closed validator + test; nothing real in git |

## 1. Understand

- Read `docs/PROGRESS.md` and the code and tests around the change. Reproduce a bug before fixing it.
- Write down in two or three lines: goal, non-goals, modules and schemas affected, who is allowed to do the new thing.
- If the request is ambiguous in a way that changes security or data, ask the user before building.

## 2. Threat model (when classified above)

Run the `threat-model` skill and keep its table: threats, mitigations, and the test that proves each mitigation. If a
mitigation cannot be built now, the feature is not built now.

## 3. Design

Run `architecture-guard`. Place the slice in the right module; define the authorization requirement, validator, errors,
idempotency key and audit entry up front, not as an afterthought.

## 4. Tests first or alongside

Use `test-strategy`. Write the failing test (bug) or the acceptance and abuse tests (feature) before or with the code.
Security behavior without a test is not considered implemented.

## 5. Implement

- Smallest change that satisfies the tests; one logical change per commit.
- Keep analyzers clean (warnings are errors). A suppression needs a one-line reason and is rare.
- No secrets, no real data, no environment-specific values, no new anonymous surface unless the model covers it.

## 6. Quality gates (all must be green before committing)

```powershell
dotnet build Evently.sln
dotnet test Evently.sln                      # affected projects at minimum; the full solution before a PR
cd src/Web; npm run typecheck; npm test      # when web code changed
```

Then exercise the change on the running stack (`local-dev-env`), including one negative case (wrong user, wrong
organization, bad input). Do not report a result you did not observe.

## 7. Security self-review

Run `security-audit` on your own diff. Fix every Critical/High; anything left is stated in the PR with the reason and the
follow-up. Run the dependency scans if packages changed.

## 8. Docs and records

Update `docs/PROGRESS.md` (what changed, how to verify, what is open). Keep public docs about how to use and secure the
system; do not publish an inventory of unfixed weaknesses.

## 9. Commit and PR (only when the user asks)

- Review `git diff --staged`: no secrets, no generated output, no local settings, no unrelated files.
- English, imperative, short message; AI attribution trailer as the session prescribes.
- PR body: summary, test plan (what was run and the result), security notes (new surface, threats considered), migration
  notes, anything not verified. CI must be green. Flag auth/payments/crypto/migration changes for human review.

## 10. Final report to the user (in Vietnamese)

State what changed, what was verified and how, what was **not** verified, and what remains. Say "secure" only about
specific, tested properties, never in general.

## Stop conditions

Stop and ask the user when: a rule here conflicts with the request; a security control would have to be weakened; a
destructive action is needed; production or a shared environment is involved; credentials or accounts other than the AI
agent accounts would be required; the threat model finds a risk you cannot mitigate in this change.
