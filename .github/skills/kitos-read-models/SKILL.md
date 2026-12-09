---
name: kitos-read-models
description: Change or review denormalized KITOS read models, their projections, and their Hangfire refresh and rebuild paths.
---

# KITOS read models

- Never backfill read-model rows through EF migrations, standalone SQL, or data
  scripts. Migrations may change the read-model schema. Regenerate existing rows
  from source entities through the scoped Hangfire full rebuild job.
- Update the projection used by the rebuild worker. Ensure source changes enqueue
  updates through the existing pipeline. For values that change as time passes,
  ensure the scheduled refresh can detect stale projections without a source edit.
- Find the configured full rebuild in
  `Presentation.Web/Infrastructure/Configuration/ApplicationPipelineExtensions.cs`
  and its scope in `Core.BackgroundJobs/Factories/RebuildReadModelsJobFactory.cs`.
  Identify the applicable job in rollout notes when the change requires a rebuild.
