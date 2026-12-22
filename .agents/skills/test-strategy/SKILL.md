---
name: test-strategy
description: >
  Test strategy and conventions for Evently: which tests a change needs (domain unit, integration with Testcontainers,
  architecture, web vitest/Playwright), mandatory security regression tests (tenant isolation, authorization, validation,
  startup validators, webhooks, idempotency, concurrency), how to run them, and how to treat flaky results. Use when
  writing, reviewing or running tests, and before declaring a change done.
---

# Test strategy

A change is not done until its behavior and its abuse cases are tested. Security behavior without a test is not
implemented.

## Test layers

| Layer | Where | Use for |
|---|---|---|
| Domain unit | `test/Modules/<M>/Evently.Modules.<M>.Domain.UnitTests` | Entity rules, value logic, state machines |
| Integration | `test/Modules/<M>/Evently.Modules.<M>.IntegrationTests` | Handlers through MediatR with real Postgres (and Keycloak for Users), pipeline behaviors, authorization, persistence, outbox |
| Architecture | `test/**/*ArchitectureTests`, `test/Evently.ArchitectureTests` | Layers, isolation, naming, endpoint conventions |
| Common | `test/Common/*` | Shared infrastructure behavior |
| End-to-end | `test/Evently.IntegrationTests` | Cross-module/service flows over HTTP |
| Web unit | `src/Web/src/**/*.test.ts(x)` (`npm test`) | Components, i18n parity, session/auth logic, safe-url |
| Browser | `src/Web/e2e` (`npm run e2e`) and manual checks via `local-dev-env` | User journeys, layout, dark/light, vi text |

## Required for every change

- **Bug fix:** a test that fails before the fix and passes after. **Feature:** acceptance tests plus the abuse cases below.
- **Security fix:** a regression test that fails if the fix is reverted.
- No test is deleted, skipped, loosened or "fixed" by weakening the assertion to make a build pass. If a test is wrong, say
  why in the commit and change it deliberately.

## Security cases to cover (pick all that apply)

- **Tenant isolation:** organization B's member gets `404` (identical to missing) for A's events, orders, payouts, members.
- **Authorization:** anonymous is rejected; wrong role/capability is rejected; the right one succeeds; staff-only actions are
  refused to organizers; step-up required where declared.
- **Validation:** boundary lengths/ranges, malformed and hostile input (long strings, control chars, bad URLs), unknown enum
  values, negative or overflowing amounts.
- **Startup validators / fail-closed config:** an `IValidateOptions<T>` test per setting that must refuse the default,
  missing, short, test-mode or dev value outside Development (model: `GatewaySecurityUnitTests`).
- **Dev-only code is unreachable in production:** guard tests for seeders, fake gateways, simulators, demo accounts.
- **Webhooks and internal calls:** bad/absent signature, expired timestamp, wrong connection, replay, wrong internal key,
  missing key (locked, not open).
- **Idempotency and concurrency:** redelivery of an event/command, double submit, parallel purchases of the last ticket,
  parallel refunds, concurrent promo-code use; assert one effect.
- **Money:** amount from the DB not the client, rounding, currency, partial refunds, fee splits.
- **Information leakage:** error bodies carry no internals; responses do not reveal other tenants' data.

## Conventions

xUnit + FluentAssertions only (no `Assert`), Bogus for data, Arrange/Act/Assert comments, integration classes in the
`[Collection]`, public test bases with `#pragma warning disable CA1515`, English data (romanized names). Test factories set
`SampleData:Enabled=false`. Never use real credentials, real personal data or external services; the fake gateway and the
Testcontainers stack are the test world.

## Running

```powershell
dotnet test Evently.sln                                          # everything (Docker required); CI uses -m:1
dotnet test test/Modules/Ticketing/Evently.Modules.Ticketing.IntegrationTests --filter "FullyQualifiedName~Takedown"
cd src/Web; npm run typecheck; npm test; npm run e2e              # web
```

Integration projects each start containers; run them one project at a time on a small machine. A test that fails only under
parallel load must be rerun alone and, if it then passes, reported as load-flaky with both results. Do not call a red run
green, and do not retry silently until it passes. Fix real flakiness (timing, shared state) rather than adding delays.

## Before reporting

List what ran and the counts. State which suites you did not run and why.
