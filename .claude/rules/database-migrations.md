---
paths:
  - "**/Migrations/**"
  - "**/Database/**"
  - "**/*Configuration.cs"
---

# Database and migration rules

Full procedure: `safe-migrations` skill. Non-negotiable:

- A migration **preserves data**. Renaming, moving or splitting a table copies the rows (`INSERT ... SELECT`) before anything
  is dropped. `DropTable`, `DropColumn`, `DELETE`, `TRUNCATE` and type narrowing need the user's explicit yes and a stated
  reason. "Dev data does not matter" is the user's call, not the agent's.
- Before any migration that rewrites or drops data, take a dump (`pg_dump`) and try the migration on a restored copy that
  contains data. A migration that only works on an empty database is not finished.
- Never edit or delete a migration that was applied anywhere shared; add a new one. Do not hand-edit snapshots.
- Never run `reset-dev`, `DROP DATABASE`, volume deletion or a destructive `docker compose down -v` without the user's yes.
- Constraints belong in the database too (unique indexes, foreign keys, check constraints), not only in code: they are the
  last defence against races and against code paths nobody reviewed.
- Raw SQL is schema-qualified and parameterized. Row-level concurrency uses locks or unique indexes, with a test.
- No secrets or real personal data in seeds or migrations; seed data is development-only and guarded by environment and an
  explicit setting.
