# Development process (always on)

Every change goes through the same gates, in this order. The `secure-dev-workflow` skill walks through them.

## Gates

1. **Understand.** Read `docs/PROGRESS.md` and the code you will touch. Do not guess behavior that a test or the code can
   show. State what the change is and what it is not.
2. **Scope and risk.** Name the modules, schemas and public surface affected. Anything touching identity, authorization,
   money, personal data, files/URLs, migrations or a new endpoint gets a `threat-model` first.
3. **Design inside the architecture** (`architecture-guard`): feature slice in the right module, no cross-module shortcuts.
4. **Test first or alongside** (`test-strategy`): bug fix = failing test first; new rule = test that proves it, including the
   negative cases (foreign organization, wrong role, bad input, replay, concurrency).
5. **Implement small.** One logical change per commit and per PR. No drive-by refactors, no unrelated formatting.
6. **Quality gate, all green locally** before you commit:
   - `dotnet build Evently.sln` (warnings are errors),
   - `dotnet test Evently.sln` for every project the change can affect (run the full solution before a PR),
   - `cd src/Web; npm run typecheck; npm test` when web code changed,
   - a real browser check of changed UI through the local stack (`local-dev-env`).
7. **Self-review.** Run `security-audit` on your own diff. Fix findings or write them in the PR; never hide them.
8. **Docs.** Update `docs/PROGRESS.md` (what changed, how to verify, what is still open) and any README section whose
   behavior changed. Public docs describe how to use and secure the system, not a list of unfixed weaknesses.
9. **Commit and PR** as below. CI must be green; human review is required for auth, payments, crypto, migrations,
   infrastructure and anything the audit flagged.

## Definition of done

- [ ] Behavior verified, not assumed: tests pass and the change was exercised on the running stack.
- [ ] Negative and abuse cases tested (authorization, tenant isolation, validation, idempotency, concurrency).
- [ ] No new warning, no suppression without a one-line reason, no skipped or deleted test.
- [ ] No secret, personal data or environment-specific value added; unsafe config fails closed.
- [ ] Migrations preserve data and were tried on a copy that had data (`safe-migrations`).
- [ ] UI text exists in both `en` and `vi`; dark and light themes checked; no hardcoded strings.
- [ ] `docs/PROGRESS.md` updated; the final message to the user states what was verified and what was not.

## Git

- Work on `develop` or a short-lived branch from it; open a PR into `main`. Never commit to `main`, never force-push,
  never rewrite pushed history, never skip hooks (`--no-verify`), never amend a commit you did not make in this session.
- Commit only when asked. Message: English, imperative subject under 72 characters, a few terse bullets, no emoji.
  End AI-authored commits and PR descriptions with the attribution lines the session prescribes.
- Do not commit generated output (`bin/`, `obj/`, `dist/`, test results, caches) or local settings.
- Review the staged diff before committing: no secrets, no debug leftovers, no unrelated files.

## Reporting

Final messages state plainly: what changed, what was verified and how, what was not verified, what remains. Never claim
"done" or "secure" for something that was not run. Failing tests are reported with their output, not hidden.
