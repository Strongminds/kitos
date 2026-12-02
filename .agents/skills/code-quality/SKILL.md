---
name: code-quality
description: Review KITOS C# changes against conventions for authorization, persistence, API contracts, and tests. Use for code reviews, code cleanup, and validation before marking implementation work complete.
---

# KITOS code quality

Review the requested change against its intended base branch, including relevant staged, unstaged, and untracked files. For review-only requests, report findings unless fixes are authorized.

## Validation

Build the affected solution and run relevant tests for implementation changes. Use structural and reference checks for documentation-only and skill-only changes.

Fix failures introduced by the change and rerun affected checks. Report pre-existing failures and unavailable prerequisites with evidence. Review new diagnostics and accidental debug output, and explain any intentional warning suppression.

## KITOS review checks

### Business behavior and authorization

- Follow `Result<T, OperationError>` and `Maybe<T>` where established. Check failure values before unwrapping, and map `OperationFailure` to the intended API response.
- Preserve authorization at service/API boundaries and organization scoping in queries. Avoid duplicate authorization machinery inside repositories.
- Preserve public API compatibility, including response mapping and validation. Keep controllers thin and use existing mapper contracts.
- Check SQL parameterization and avoid exposing credentials or sensitive user data in output and logs.

### Persistence

For repository changes, read `.agents/skills/kitos-repositories/SKILL.md` (path relative to the repository root). Prefer `IGenericRepository<T>` or `GenericRepository<T>` whenever possible.

Preserve save and transaction boundaries, tracking choices, concurrency handling, and domain events. Use the established transaction abstraction for the affected service; specialized infrastructure operations may require direct context access. Do not force KITOS abstractions onto PubSub's separate context.

Inspect EF Core migrations in the correct location:

- KITOS: `Infrastructure.DataAccess/Migrations/EfCore/`, with `KitosContextModelSnapshot.cs`.
- PubSub: `PubSub.Infrastructure.DataAccess/Migrations/`, with `PubSubContextModelSnapshot.cs`.

Validate upgrade and rollback behavior when changing migrations. Keep generated metadata consistent with the final schema. Historical EF6 migrations are not the active migration workflow. Check provider assumptions against the actual context configuration.

Review query materialization, pagination, eager loading, and N+1 risks. Keep affected overview/read models and their update paths consistent with domain changes.

### Structure and dependency injection

Respect layering between domain model, domain services, application services, infrastructure, and presentation. Register dependencies in the affected application's active composition root; KITOS registrations are in `Presentation.Web/Infrastructure/DI/KitosServiceRegistration.cs`. Check lifetimes and shared context ownership. Do not default to legacy `Infrastructure.Ninject` merely because that project remains in the solution.

For domain-field changes, follow `.github/skills/kitos-domain-models/SKILL.md`: creation/update methods own assignments, fields are propagated end to end, and internal callers preserve unrelated metadata.

Follow nearby naming and nullable conventions. Remove defects and obsolete code in the changed area without broad unrelated refactors. Comments should explain non-obvious reasons and constraints.

## Tests and reporting

Use existing relevant tests first. Add focused tests for changed behavior, especially organization isolation, authorization, API compatibility, duplicate delivery, and concurrency when affected. Follow nearby xUnit/Moq conventions; use `WithAutoFixture` where helpful, without requiring it for every test. Use integration or container tests when the behavior depends on real HTTP or database semantics, and report unavailable prerequisites.

For reviews, report actionable findings with file/line references and practical consequences. For fixes, summarize changes and validation. Distinguish passed checks, skipped checks, remaining warnings, and blockers; do not present an unrun test or a heuristic check as proof of correctness.
