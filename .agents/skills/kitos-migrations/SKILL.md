---
name: kitos-migrations
description: Create, repair, or review KITOS and PubSub EF Core database migrations. Use when changing a persisted model, adding migration SQL, or fixing migration execution.
---

# KITOS migrations

## Preserve migration history

Never edit, regenerate, rename, delete, or reorder a historical migration or its designer. This applies to every migration already checked in or applied to a database, including the latest checked-in migration. Only revise a new migration scaffolded for the current change while it remains unpublished and unapplied.

Use a new forward migration to correct existing databases. If a historical migration fails before the new migration can run, fix the cause outside historical files. For SQL translation defects, inspect the provider SQL generator. Verify both the path through the original migration and the upgrade from an already-migrated database.

## Scaffold and verify

- Use the active EF Core context and its migration directory. KITOS migrations live in `Infrastructure.DataAccess/Migrations/EfCore/` with `KitosContextModelSnapshot.cs`. PubSub migrations live in `PubSub.Infrastructure.DataAccess/Migrations/` with their own snapshot. Preserve the legacy EF6 archive.
- Update the current mapping when the physical schema changes and scaffold with EF Core tooling. Keep the new migration, its generated designer, and the current snapshot consistent. For a SQL-only repair, scaffold an empty migration and put the SQL in its `Up` method. Keep the snapshot unchanged when the model is unchanged.
- Inspect the generated upgrade and rollback SQL and verify that the current model has no pending changes. Exercise fresh and existing database paths when the repair affects both.
- Before finishing, compare staged and unstaged migration changes with the starting state. Confirm that your changes to migration directories consist only of the new migration pair and, when needed, the current snapshot. Preserve any pre-existing user changes.
