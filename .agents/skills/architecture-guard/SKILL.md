---
name: architecture-guard
description: >
  Architecture compliance and recipes for Evently's backend: modular monolith plus Ticketing and Payments microservices,
  Clean Architecture layers, module isolation, DDD, CQRS, naming, integration events (outbox/inbox), replicas, and how to add a
  feature, endpoint, integration event or module with security built in. Use when designing, scaffolding or reviewing
  backend code.
---

# Architecture guard

Source of truth: the architecture tests (`test/Evently.ArchitectureTests`, `test/Modules/*/Evently.Modules.*.ArchitectureTests`)
and `Directory.Build.props` (warnings are errors, `AnalysisMode All`, SonarAnalyzer). Read them before judging code; run
them after changing structure: `dotnet test test/Modules/<M>/Evently.Modules.<M>.ArchitectureTests`.

## Module map

| Module | Host | Owns |
|---|---|---|
| Users | Evently.Api | Accounts, roles, permissions (Keycloak sync) |
| Organizations | Evently.Api | Organizations, members, invitations, seller of record, audit, blocked identities |
| Events | Evently.Api | Catalog, events, ticket types, design, moderation, discovery |
| Attendance | Evently.Api | Check-in and ticket validation |
| Ticketing | Evently.Ticketing.Api | Carts, orders, saga, transfers, promo codes, revenue, fees |
| Payments | Evently.Payments.Api | Gateways, credential vault, payments, refunds, webhooks, connections |

Each module = `Domain`, `Application`, `Infrastructure`, `Presentation`, `IntegrationEvents` + its own schema and `DbContext`.
Heavy or isolated contexts become services; a module moves between hosts only with the user's agreement.

## Layer matrix (enforced)

| Layer | May depend on | Must not depend on |
|---|---|---|
| Domain | `Common.Domain` | everything else |
| Application | `Common.Application`, own Domain, own IntegrationEvents | Infrastructure, Presentation |
| Presentation | own Application, other modules' IntegrationEvents | Infrastructure, own Domain directly |
| Infrastructure | anything (composition root) | n/a |
| IntegrationEvents | `Common.Application` | Domain, Application, Infrastructure, Presentation |

Across modules: only another module's `IntegrationEvents`, only from Presentation. No shared tables, no cross-schema joins,
no shared DbContext. A module that needs another's data keeps a **replica** filled by integration events; Ticketing → Payments
also uses the authenticated internal API behind an abstraction in Ticketing.Application.

## Review checklist

1. **Layers/isolation:** no forbidden `using` or `ProjectReference`; no package that breaks the layer (EF/MassTransit in Domain).
2. **DDD:** private setters, private parameterless ctor, static factory returning `Result<T>`, domain events raised in the
   entity, `IReadOnlyCollection<T>` exposed, repository interfaces in Domain, rules in the domain not in handlers.
3. **CQRS:** commands use repositories + `IUnitOfWork` and return `Result`/`Result<Guid>`; queries use Dapper
   (`IDbConnectionFactory`), never mutate, DTOs live in Application; schema-qualified SQL.
4. **Naming:** `{Action}{Aggregate}Command|Handler|Validator`, `...Query|QueryHandler`, `{Aggregate}{Action}DomainEvent`,
   `...IntegrationEvent`, `{Aggregate}Errors` with codes `{Aggregate}.{Name}`, `{Action}{Aggregate}Endpoint`, `I{Aggregate}Repository`.
5. **Style:** `internal sealed` handlers/validators/endpoints; `record` commands/queries/responses; primary constructors;
   file-scoped namespaces; collection expressions; `IDateTimeProvider` (never `DateTime.UtcNow`); `Guid.CreateVersion7()`;
   `Result` instead of exceptions for business failures; no `#nullable disable`.
6. **Endpoints:** explicit authorization policy, tags, name, summary, `Produces`/`ProducesProblem`, `result.Match(...)`, a private
   `Request` record (no entity binding).
7. **Messaging:** outbox for publishing, inbox + idempotent handler for consuming, events are facts in past tense, payload
   minimal (ids and the data consumers need), no secrets or personal data beyond need.
8. **Security (see `security-audit`):** scoped interface + least capability, validator, audit, no client-trusted ids.

Severity: **Critical** breaks isolation or layers; **Major** violates DDD/CQRS or puts rules/IO in the wrong place; **Minor**
naming/metadata drift; **Info** style. Offer the fix with each finding.

## Recipe: add a feature (vertical slice)

1. Domain: entity method returning `Result`, errors in `{Aggregate}Errors`, domain event if others must know.
2. Application `Application/<Feature>/`: `XCommand : ICommand[<T>], I<Scope>Scoped` (set `RequiredCapability`), `XCommandValidator`
   (caps, ranges, allowlists), `XCommandHandler` (load by the scoped id, call the domain, `SaveChangesAsync`), response record.
3. Presentation: `XEndpoint : IEndpoint` with policy, `ICurrentActor` for the actor, `Request` record, OpenAPI metadata.
4. Infrastructure: EF configuration, repository method, constraints/unique index, migration (`safe-migrations`).
5. Tests (`test-strategy`): happy path, validation, foreign organization (404), wrong role, replay/concurrency, audit entry.
6. i18n keys en+vi for any UI; `docs/PROGRESS.md`.

## Recipe: integration event

1. Entity raises `{Aggregate}{Action}DomainEvent`. 2. Application `DomainEventHandler<T>` maps it to
`{Aggregate}{Action}IntegrationEvent` (in the module's IntegrationEvents project) and publishes through `IEventBus`
(outbox). 3. Consumer: in the other module's Presentation an `IntegrationEventHandler<T>` that sends a command which updates the
replica idempotently (inbox dedupes; the handler must also be safe to run twice). 4. Test both sides plus redelivery.
Treat incoming events as untrusted input: validate, scope, never let an event grant authority.

## Recipe: new module or service

Ask the user first. Then: five projects + test projects (domain unit, integration, architecture) + schema + `DbContext` +
outbox/inbox jobs + `Add<Module>Module(...)` in the host `Program.cs` + options validators (fail closed) + gateway route
only for endpoints meant to be public (never `internal/**`) + docs. Register nothing anonymous without a threat model.
