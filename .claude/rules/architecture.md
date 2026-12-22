---
paths:
  - "src/**/*.cs"
  - "test/**/*.cs"
---

# Architecture rules (backend)

The architecture tests (`test/**/*ArchitectureTests`) are the enforced truth; when this file and a test disagree, the test
wins and this file is fixed. Full checklist and recipes: `architecture-guard` skill.

## Shape

- Hosts: `Evently.Api` = Users + Organizations + Events + Attendance; `Evently.Ticketing.Api` = Ticketing;
  `Evently.Payments.Api` = Payments; `Evently.Gateway` (YARP) = the only public entry point;
  `Evently.Console.Api` = staff routes only (`IConsoleEndpoint`, realm `evently-staff`, schema `console`), never behind the
  gateway, and no other host maps a `console/*` route. Heavy or isolated contexts are
  separate services; light ones stay in the monolith. Do not move a module between hosts without asking.
- Each module has `Domain`, `Application`, `Infrastructure`, `Presentation`, `IntegrationEvents` projects and its own
  Postgres schema and `DbContext`. Features are vertical slices inside `Application/<Feature>/` (command or query, handler,
  validator, response).

## Dependencies (NetArchTest enforces)

- Domain → `Common.Domain` only. Application → `Common.Application`, own Domain, own IntegrationEvents. Presentation → own
  Application and **other modules' IntegrationEvents** (only here). Infrastructure may reference everything (composition
  root). IntegrationEvents → `Common.Application` only.
- A module never references another module's Domain, Application, Infrastructure or Presentation, and never reads its
  tables. Cross-module and cross-service data moves by integration events (outbox/inbox, idempotent handlers) into local
  replicas, or by the authenticated internal API, never by shared tables or ad-hoc HTTP.
- Payments is the only code that sees gateway credentials. Other modules hold replicas of what they need.

## Patterns

- DDD: entities have private setters and a private parameterless constructor, are created through static factories returning
  `Result<T>`, raise domain events inside the entity, expose `IReadOnlyCollection<T>`. Repository interfaces live in Domain.
- CQRS: commands go through EF repositories + `IUnitOfWork`; queries use Dapper through `IDbConnectionFactory` and never
  mutate. Handlers orchestrate; business rules live in the domain.
- Business failures are `Result`/`Error` values (`{Aggregate}Errors`, code `{Aggregate}.{Name}`), not exceptions.
- Handlers, validators, endpoints: `internal sealed class`; commands, queries, responses: `record`; time from
  `IDateTimeProvider`; new ids `Guid.CreateVersion7()`; file-scoped namespaces; collection expressions.
- Endpoints: `{Action}{Aggregate}Endpoint : IEndpoint`, explicit authorization policy, OpenAPI tags/name/summary,
  `result.Match(Results.Ok, ApiResults.Problem)`.
- Migrations and schema changes: follow the `safe-migrations` skill.
