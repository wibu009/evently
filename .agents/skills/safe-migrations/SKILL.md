---
name: safe-migrations
description: >
  Procedure for EF Core migrations and schema changes in Evently: per-module commands, data-preserving design
  (expand/contract), backup with pg_dump, rehearsal on a restored copy with data, review of the generated SQL, rollback, and
  the extra care needed when moving data between modules or schemas. Use for anything under Migrations/, a new table or
  column, a module extraction, or any change that can lose or corrupt data.
---

# Safe migrations

A migration that only works on an empty database is not finished. Past lesson: a module-extraction migration created empty
tables and left the old organization data behind, so upgrading an existing database silently lost it. Never repeat that.

## Rules

1. **Preserve data.** Rename/move/split = create new, copy rows (`INSERT ... SELECT`), verify, only then drop in a later
   migration (expand/contract). `DropTable`, `DropColumn`, `DELETE`, `TRUNCATE`, narrowing a type or tightening a constraint
   on existing rows need the user's explicit yes with the reason.
2. **Back up first.** Take a dump before applying anything that rewrites or drops data, and keep it outside the repository.
3. **Rehearse on a copy with data.** Restore the dump into a scratch database, apply the migration there, compare row counts and
   a few records before and after. Apply to the real database only after that.
4. **Constraints in the database** (unique, foreign key, check) protect against races and unreviewed code paths; add them.
5. **Never edit an applied migration** or hand-edit a snapshot. Add a new migration; keep `Up` and `Down` honest.
6. **Secrets and real personal data never go into a migration or seed.**
7. **Two services, one database:** each module owns its schema. A change that crosses schemas (replicas, extraction) needs a
   data copy step and a plan for events in flight; ask the user before moving ownership.

## Commands

Each module has one `DbContext` in `Evently.Modules.<M>.Infrastructure`; the startup project is the host that runs the module.

| Module | `--context` | `--startup-project` |
|---|---|---|
| Users, Organizations, Events, Attendance | `UsersDbContext`, `OrganizationsDbContext`, `EventsDbContext`, `AttendanceDbContext` | `src/API/Evently.Api` |
| Ticketing | `TicketingDbContext` | `src/API/Evently.Ticketing.Api` |
| Payments | `PaymentsDbContext` | `src/API/Evently.Payments.Api` |

```powershell
dotnet ef migrations add <Name> `
  --project src/Modules/<M>/Evently.Modules.<M>.Infrastructure `
  --startup-project <host> --context <M>DbContext -o Database/Migrations
dotnet ef migrations script <FromMigration> <ToMigration> `
  --project <same> --startup-project <host> --context <M>DbContext      # read the SQL
```

Generated files use block-scoped namespaces: convert them to file-scoped (analyzer IDE0161 fails the build otherwise) in both
the migration and its `.Designer.cs`. `dotnet ef migrations remove` needs a reachable database; if it is not, delete the
migration and designer files and restore the `BuildModel` body of the model snapshot from the previous designer.

## Procedure

1. **Design:** write the target schema and the data movement; classify each statement as additive, copy, or destructive.
2. **Generate** the migration; read the generated C# and the SQL script line by line.
3. **Back up:**
   ```powershell
   docker exec evently.write.database pg_dump -U postgres -d evently --no-owner > "$env:TEMP\evently-backup.sql"
   ```
4. **Rehearse:** create `evently_rehearsal`, restore the dump into it
   (`docker exec -i evently.write.database psql -U postgres -d evently_rehearsal < backup.sql`), then
   `dotnet ef database update --connection "<connection string of evently_rehearsal>" --project ... --startup-project ...`.
   Compare counts and spot-check rows; drop the rehearsal database afterwards.
5. **Test:** integration tests with data in the old shape that must survive (seed it, migrate, assert).
6. **Apply** through the normal startup path; check the host logs for the migration and any seeding warnings.
7. **Verify** through the running apps (not only SQL): the data is reachable and correct for its owners.
8. **Rollback plan:** the dump (restore) and, if possible, a working `Down`. State it in the PR.

## Report

State the data affected, the backup location, what was rehearsed and the counts before/after, and anything destructive that
the user approved. If any of that was not done, say so.
